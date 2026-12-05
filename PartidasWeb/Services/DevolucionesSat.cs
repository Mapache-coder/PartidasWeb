using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record CasoDevolucion(Guid Id, Guid ExpedienteId, Guid Revision, EstadoDevolucionSat Estado,
    bool Excepcional, decimal Importe, string Moneda, DateTimeOffset? CompletadaUtc, MotivoDevolucionSat? MotivoControlado);
public sealed record DevolucionVirtualPendiente(CasoDevolucion Caso, Guid Clave);
public sealed record OrdenDevolucion(CasoDevolucion Caso, string Referencia, DateTimeOffset VenceUtc, Guid ClaveEjecucion);
public sealed record CobroPorConciliar(Guid ExpedienteId, Guid Cobro, DateTimeOffset FechaUtc, decimal Importe);
public sealed record EvidenciaDevolucion(CasoDevolucion Caso, string Motivo, string Evidencia);
public sealed record ResultadoDevolucion(string Codigo, Guid? Id = null, Guid? ExpedienteId = null)
{
    public bool Exito => Id.HasValue;
}

public sealed class DevolucionesSat(AuditoriaDbContext db, IdentityDbContext identity, SolicitudesCiudadanas m03, TimeProvider clock,
    AvisosOperativos? avisos = null)
{
    public Task<List<CasoDevolucion>> PropiasAsync(string actor, Guid expediente, CancellationToken ct) =>
        Resumen(db.DevolucionesSatV2.AsNoTracking().Where(x => x.ExpedienteId == expediente && x.Solicitud.SolicitanteId == actor)
            .OrderBy(x => x.Id)).ToListAsync(ct);

    public Task<bool> EsPropioAsync(string actor, Guid expediente, CancellationToken ct) =>
        db.SolicitudesCiudadanas.AnyAsync(x => x.ExpedienteId == expediente && x.SolicitanteId == actor, ct);

    public async Task<List<CasoDevolucion>> AdministracionAsync(string actor, CancellationToken ct) =>
        await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct)
            ? await Resumen(db.DevolucionesSatV2.AsNoTracking().OrderBy(x => x.Estado).ThenBy(x => x.Id)).ToListAsync(ct) : [];

    public async Task<EvidenciaDevolucion?> RevisionAsync(string actor, Guid id, CancellationToken ct) =>
        await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct)
            ? await db.DevolucionesSatV2.AsNoTracking().Where(x => x.Id == id).Select(x => new EvidenciaDevolucion(
                new(x.Id, x.ExpedienteId, x.Revision, x.Estado, x.Excepcional, x.Importe, x.Moneda, x.CompletadaUtc, x.MotivoControlado), x.Motivo, x.Evidencia))
                .SingleOrDefaultAsync(ct) : null;

    public async Task<List<CobroPorConciliar>> TardiosAsync(string actor, CancellationToken ct) =>
        await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct)
            ? await CobrosPendientes()
                .OrderBy(x => x.OcurridoUtc).Select(x => new CobroPorConciliar(x.ExpedienteId, x.Referencia, x.OcurridoUtc, x.Importe!.Value)).ToListAsync(ct) : [];

    private IQueryable<HechoSolicitud> CobrosPendientes() =>
        db.HechosSolicitudes.AsNoTracking().Where(x => x.Tipo == TipoHechoSolicitud.PagoConfirmado &&
            x.Resultado == "CONCILIACION_EXCEPCIONAL" && x.Importe != null &&
            !db.DevolucionesSatV2.Any(d => d.CobroRef == x.Referencia));

    internal async Task<List<Guid>> TareasEvaluacionAsync(string actor, CancellationToken ct) =>
        await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct)
            ? await db.DevolucionesSatV2.AsNoTracking().Where(x => x.Estado == EstadoDevolucionSat.Evaluacion)
                .Select(x => x.Id).Concat(CobrosPendientes().Select(x => x.Referencia)).ToListAsync(ct) : [];

    public async Task<ResultadoDevolucion> EvaluarAsync(string actor, Guid expediente, Guid? cobroTardio, string? motivo, string? evidencia,
        Guid clave, Guid correlacion, CancellationToken ct, MotivoDevolucionSat? motivoControlado)
    {
        motivo = motivo?.Trim();
        evidencia = evidencia?.Trim();
        var excepcional = cobroTardio.HasValue;
        if (!DatosValidos(motivo, evidencia, clave, correlacion) ||
            motivoControlado is not { } tipo || !Enum.IsDefined(tipo) || tipo.EsExcepcional() != excepcional)
            return new("DATOS_INVALIDOS");
        if (!excepcional)
            return new("IMPOSIBILIDAD_NO_CONFIRMADA");
        if (!db.Database.IsRelational()) return new("ALMACEN_NO_DISPONIBLE");
        if (!await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct))
            return new("RECURSO_NO_DISPONIBLE");
        await using var tx = await BloquearAsync(expediente, ct);
        if (tx is null) return new("RECURSO_NO_DISPONIBLE");
        if (!await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct))
            return new("RECURSO_NO_DISPONIBLE");
        var solicitud = await db.SolicitudesCiudadanas.Include(x => x.Expediente).SingleAsync(x => x.ExpedienteId == expediente, ct);
        var referencia = cobroTardio!.Value;
        var hecho = await db.HechosSolicitudes.AsNoTracking().SingleOrDefaultAsync(x => x.ExpedienteId == expediente &&
            x.Tipo == TipoHechoSolicitud.PagoConfirmado && x.Referencia == referencia, ct);
        if (hecho?.OrdenId is not { } orden || hecho.Importe != solicitud.Importe || hecho.Moneda != solicitud.Moneda ||
            hecho.Resultado != "CONCILIACION_EXCEPCIONAL") return new("COBRO_NO_ACREDITADO");
        var existente = await db.DevolucionesSatV2.SingleOrDefaultAsync(x => x.CobroRef == referencia, ct);
        var huella = Huella(motivo, evidencia, tipo.ToString());
        if (existente is not null)
            return await RepetidoAsync(existente, clave, actor, "EVALUADA", huella, ct) ?? new("COBRO_YA_EVALUADO");
        if (await EsDuplicadoOrdinarioAsync(orden, hecho.OcurridoUtc, referencia, ct))
            return new("COBRO_NO_ACREDITADO");
        if (!await MotivoExcepcionalAcreditadoAsync(hecho, tipo, ct))
            return new("MOTIVO_NO_ACREDITADO");
        var caso = new DevolucionSatV2 { ExpedienteId = expediente, OrdenId = orden, CobroRef = referencia,
            Excepcional = true, Importe = hecho.Importe.Value, Moneda = hecho.Moneda!,
            Motivo = motivo!, MotivoControlado = tipo, Evidencia = evidencia! };
        db.DevolucionesSatV2.Add(caso);
        return await ConfirmarAsync(tx, caso, actor, clave, correlacion, "EVALUADA", huella, ct, motivo, evidencia);
    }

    internal async Task VincularImposibilidadAsync(EvaluacionImposibilidadEmision propuesta, SolicitudCiudadana solicitud,
        string actor, Guid correlacion, CancellationToken ct)
    {
        var evidencia = await (from cobro in db.CobrosSatV2
                              join hecho in db.HechosSolicitudes on cobro.Referencia equals hecho.Referencia
                              where cobro.ExpedienteId == solicitud.ExpedienteId && cobro.OrdenId == solicitud.OrdenId &&
                                  cobro.FechaUtc == solicitud.PagoConfirmadoUtc && hecho.ExpedienteId == cobro.ExpedienteId &&
                                  hecho.OrdenId == cobro.OrdenId && hecho.OcurridoUtc == cobro.FechaUtc &&
                                  hecho.Tipo == TipoHechoSolicitud.PagoConfirmado && hecho.Resultado == "APLICADO" &&
                                  hecho.Importe == solicitud.Importe && hecho.Moneda == solicitud.Moneda
                              select cobro).SingleOrDefaultAsync(ct);
        if (evidencia is null || await db.DevolucionesSatV2.AnyAsync(x => x.CobroRef == evidencia.Referencia, ct))
            return;
        var motivo = propuesta.Motivo.Nombre();
        var caso = new DevolucionSatV2 { ExpedienteId = solicitud.ExpedienteId, OrdenId = evidencia.OrdenId,
            CobroRef = evidencia.Referencia, Importe = solicitud.Importe, Moneda = solicitud.Moneda,
            Motivo = motivo, MotivoControlado = propuesta.Motivo, Evidencia = propuesta.Evidencia };
        db.DevolucionesSatV2.Add(caso);
        db.EventosDevolucionSat.Add(new() { DevolucionId = caso.Id, ActorId = actor, Clave = propuesta.Id,
            Operacion = "EVALUADA", Huella = Huella(motivo, propuesta.Evidencia, propuesta.Motivo.ToString()), Motivo = motivo,
            Evidencia = propuesta.Evidencia, Correlacion = correlacion, FechaUtc = clock.GetUtcNow() });
    }

    public async Task<ResultadoDevolucion> GestionarAsync(string actor, Guid id, Guid revision, string accion, string? motivo,
        string? evidencia, Guid clave, Guid correlacion, CancellationToken ct)
    {
        motivo = motivo?.Trim();
        evidencia = evidencia?.Trim();
        if (clave == Guid.Empty || correlacion == Guid.Empty || motivo is not { Length: > 0 and <= 500 } ||
            evidencia is { Length: > 1000 } || accion is not ("Autorizar" or "Denegar" or "Reevaluar" or "Reemitir"))
            return new("DATOS_INVALIDOS");
        if (!db.Database.IsRelational()) return new("ALMACEN_NO_DISPONIBLE");
        if (!await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct)) return new("RECURSO_NO_DISPONIBLE");
        var expediente = await db.DevolucionesSatV2.Where(x => x.Id == id).Select(x => (Guid?)x.ExpedienteId).SingleOrDefaultAsync(ct);
        if (expediente is null) return new("RECURSO_NO_DISPONIBLE");
        await using var tx = await BloquearAsync(expediente.Value, ct);
        if (!await AutorizadoAsync(actor, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat, ct)) return new("RECURSO_NO_DISPONIBLE");
        var caso = await CargarAsync(id, ct);
        var huella = Huella(motivo, evidencia);
        if (await RepetidoAsync(caso, clave, actor, accion, huella, ct) is { } previo) return previo;
        if (caso.Revision != revision) return new("CONFLICTO_CONCURRENCIA");
        CodigoDevolucionSat? nuevo = null;
        switch (accion)
        {
            case "Autorizar" when caso.Estado == EstadoDevolucionSat.Evaluacion && await ElegibleAsync(caso, ct):
                caso.Estado = EstadoDevolucionSat.Autorizada;
                caso.AutorizadorId = actor;
                if (!caso.Excepcional) CambiarSolicitud(caso.Solicitud, EstadoExpediente.EnDevolucion);
                if (caso.MotivoControlado is null) nuevo = Emitir(caso);
                break;
            case "Denegar" when caso.Estado == EstadoDevolucionSat.Evaluacion:
                caso.Estado = EstadoDevolucionSat.Denegada;
                break;
            case "Reevaluar" when caso.Estado == EstadoDevolucionSat.Denegada && !string.IsNullOrWhiteSpace(evidencia) &&
                !await db.EventosDevolucionSat.AnyAsync(x => x.DevolucionId == id && x.Evidencia == evidencia, ct):
                caso.Estado = EstadoDevolucionSat.Evaluacion;
                caso.Motivo = motivo;
                caso.Evidencia = evidencia;
                break;
            case "Reemitir" when caso.MotivoControlado is null && caso.Estado == EstadoDevolucionSat.Autorizada && await ElegibleAsync(caso, ct):
                var anterior = caso.Codigos.Single(x => x.Vigente);
                anterior.Vigente = false;
                await db.SaveChangesAsync(ct);
                nuevo = Emitir(caso);
                break;
            default:
                return new("TRANSICION_NO_PERMITIDA");
        }
        return await ConfirmarAsync(tx!, caso, actor, clave, correlacion, accion, huella, ct, motivo, evidencia, nuevo?.Id);
    }

    public async Task<OrdenDevolucion?> OrdenPropiaAsync(string actor, Guid id, CancellationToken ct)
    {
        var caso = await db.DevolucionesSatV2.AsNoTracking().Include(x => x.Codigos).SingleOrDefaultAsync(x =>
            x.Id == id && x.MotivoControlado == null && x.Solicitud.SolicitanteId == actor && x.Estado == EstadoDevolucionSat.Autorizada, ct);
        return caso is null ? null : VistaOrden(caso, caso.Codigos.Single(x => x.Vigente), Guid.Empty);
    }

    public async Task<OrdenDevolucion?> CajaAsync(string actor, string? referencia, CancellationToken ct)
    {
        if (PagosSatV2.LimpiarReferencia(referencia) is not { } codigo ||
            !await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)) return null;
        var caso = await db.DevolucionesSatV2.AsNoTracking().Include(x => x.Codigos).SingleOrDefaultAsync(x =>
            x.MotivoControlado == null && x.AutorizadorId != actor && (x.Estado == EstadoDevolucionSat.Autorizada || x.Estado == EstadoDevolucionSat.EnEjecucion) &&
            x.Codigos.Any(c => c.Vigente && c.Referencia == codigo), ct);
        if (caso is null) return null;
        var vigente = caso.Codigos.Single(x => x.Vigente);
        if (caso.Estado == EstadoDevolucionSat.Autorizada && vigente.VenceUtc <= clock.GetUtcNow()) return null;
        return VistaOrden(caso, vigente, caso.ClaveEjecucion ?? Guid.NewGuid());
    }

    public async Task<IReadOnlyList<DevolucionVirtualPendiente>> BandejaVirtualAsync(string actor, CancellationToken ct)
    {
        if (!await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)) return [];
        var casos = await CasosVirtuales(actor)
            .OrderByDescending(x => x.Estado).ThenBy(x => x.Id)
            .Select(x => new { Caso = new CasoDevolucion(x.Id, x.ExpedienteId, x.Revision, x.Estado, x.Excepcional,
                x.Importe, x.Moneda, x.CompletadaUtc, x.MotivoControlado), x.ClaveEjecucion }).ToListAsync(ct);
        return casos.Select(x => new DevolucionVirtualPendiente(x.Caso, x.ClaveEjecucion ?? Guid.NewGuid())).ToList();
    }

    public async Task<int> ContarBandejaVirtualAsync(string actor, CancellationToken ct) =>
        await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)
            ? await CasosVirtuales(actor).CountAsync(ct) : 0;

    internal async Task<List<Guid>> TareasBandejaVirtualAsync(string actor, CancellationToken ct) =>
        await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)
            ? await CasosVirtuales(actor).Select(x => x.Id).ToListAsync(ct) : [];

    private IQueryable<DevolucionSatV2> CasosVirtuales(string actor) =>
        db.DevolucionesSatV2.AsNoTracking().Where(x => x.MotivoControlado != null && x.AutorizadorId != actor &&
            (x.Estado == EstadoDevolucionSat.EnEjecucion || x.Estado == EstadoDevolucionSat.Autorizada));

    public async Task<ResultadoDevolucion> EjecutarVirtualAsync(string actor, Guid id, Guid clave, Guid correlacion, CancellationToken ct)
    {
        if (id == Guid.Empty || clave == Guid.Empty || correlacion == Guid.Empty) return new("DATOS_INVALIDOS");
        if (!db.Database.IsRelational()) return new("ALMACEN_NO_DISPONIBLE");
        if (!await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)) return new("RECURSO_NO_DISPONIBLE");
        var expediente = await db.DevolucionesSatV2.Where(x => x.Id == id && x.MotivoControlado != null)
            .Select(x => (Guid?)x.ExpedienteId).SingleOrDefaultAsync(ct);
        return expediente is null ? new("RECURSO_NO_DISPONIBLE") :
            await EjecutarVinculadaAsync(actor, id, expediente.Value, null, clave, correlacion, ct);
    }

    public async Task<ResultadoDevolucion> EjecutarAsync(string actor, string? referencia, string? dniBeneficiario,
        Guid clave, Guid correlacion, CancellationToken ct)
    {
        if (PagosSatV2.LimpiarReferencia(referencia) is not { } codigo || !CitizenIdentity.IsDni(dniBeneficiario) || clave == Guid.Empty || correlacion == Guid.Empty)
            return new("DATOS_INVALIDOS");
        if (!db.Database.IsRelational()) return new("ALMACEN_NO_DISPONIBLE");
        if (!await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)) return new("RECURSO_NO_DISPONIBLE");
        var id = await db.CodigosDevolucionSat.Where(x => x.Referencia == codigo).Select(x => (Guid?)x.DevolucionId).SingleOrDefaultAsync(ct);
        if (id is null) return new("RECURSO_NO_DISPONIBLE");
        var datos = await db.DevolucionesSatV2.Where(x => x.Id == id).Select(x => new { x.ExpedienteId, x.Solicitud.SolicitanteId }).SingleAsync(ct);
        if (!await identity.Users.AnyAsync(x => x.Id == datos.SolicitanteId && x.Dni == dniBeneficiario, ct))
            return new("BENEFICIARIO_NO_COINCIDE");
        return await EjecutarVinculadaAsync(actor, id.Value, datos.ExpedienteId, codigo, clave, correlacion, ct);
    }

    private async Task<ResultadoDevolucion> EjecutarVinculadaAsync(string actor, Guid id, Guid expediente, string? codigo,
        Guid clave, Guid correlacion, CancellationToken ct)
    {
        var huella = Huella(codigo ?? id.ToString("N"), null);
        var reserva = await ReservarEjecucionAsync(actor, codigo, id, expediente, clave, correlacion, huella, ct);
        if (reserva.Codigo != "RESERVADA") return reserva;
        db.ChangeTracker.Clear();
        await using var tx = await BloquearAsync(expediente, ct);
        if (!await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)) return new("RECURSO_NO_DISPONIBLE");
        var caso = await CargarAsync(id, ct);
        if (string.Equals(caso.AutorizadorId, actor, StringComparison.OrdinalIgnoreCase)) return new("SEPARACION_REQUERIDA");
        if (caso.Estado == EstadoDevolucionSat.Completada && caso.ClaveEjecucion == clave)
            return new("COMPLETADA", caso.Id, caso.ExpedienteId);
        if (caso.Estado != EstadoDevolucionSat.EnEjecucion || caso.ClaveEjecucion != clave || !await ElegibleAsync(caso, ct))
            return new("TRANSICION_NO_PERMITIDA");
        var vigente = caso.Codigos.SingleOrDefault(x => x.Vigente && x.Referencia == codigo);
        if (codigo is not null && vigente is null) return new("TRANSICION_NO_PERMITIDA");
        caso.Estado = EstadoDevolucionSat.Completada;
        caso.EjecutorId = actor;
        caso.CompletadaUtc = clock.GetUtcNow();
        if (vigente is not null) vigente.Vigente = false;
        var aplicado = await m03.AplicarVinculadoAsync(new(expediente, TipoHechoSolicitud.DevolucionCompletada,
            caso.Id, caso.OrdenId, caso.CompletadaUtc.Value, caso.Solicitud.Revision, correlacion), ct);
        if (!aplicado.Exito) return new(aplicado.Codigo);
        return await ConfirmarAsync(tx!, caso, actor, Guid.NewGuid(), correlacion, "COMPLETADA", huella, ct, codigo: vigente?.Id);
    }

    private async Task<ResultadoDevolucion> ReservarEjecucionAsync(string actor, string? codigo, Guid id, Guid expediente,
        Guid clave, Guid correlacion, string huella, CancellationToken ct)
    {
        await using var tx = await BloquearAsync(expediente, ct);
        if (!await AutorizadoAsync(actor, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat, ct)) return new("RECURSO_NO_DISPONIBLE");
        var caso = await CargarAsync(id, ct);
        if ((codigo is null) != (caso.MotivoControlado is not null)) return new("RECURSO_NO_DISPONIBLE");
        if (string.Equals(caso.AutorizadorId, actor, StringComparison.OrdinalIgnoreCase)) return new("SEPARACION_REQUERIDA");
        var previo = await db.EventosDevolucionSat.AsNoTracking().SingleOrDefaultAsync(x => x.DevolucionId == id && x.Clave == clave, ct);
        if (previo is not null)
        {
            if (caso.ClaveEjecucion != clave || previo.Operacion != "RESERVADA" || previo.Huella != huella)
                return new("CLAVE_EN_USO");
            return new(caso.Estado == EstadoDevolucionSat.Completada ? "COMPLETADA" : "RESERVADA", id, expediente);
        }
        var vigente = caso.Codigos.SingleOrDefault(c => c.Vigente && c.Referencia == codigo);
        if (caso.Estado != EstadoDevolucionSat.Autorizada ||
            codigo is not null && (vigente is null || vigente.VenceUtc <= clock.GetUtcNow()) || !await ElegibleAsync(caso, ct))
            return new("TRANSICION_NO_PERMITIDA");
        caso.Estado = EstadoDevolucionSat.EnEjecucion;
        caso.EjecutorId = actor;
        caso.ClaveEjecucion = clave;
        return await ConfirmarAsync(tx!, caso, actor, clave, correlacion, "RESERVADA", huella, ct, codigo: vigente?.Id);
    }

    private async Task<bool> ElegibleAsync(DevolucionSatV2 caso, CancellationToken ct)
    {
        var solicitud = caso.Solicitud;
        var estado = solicitud.Expediente.Estado;
        if (!caso.Excepcional)
            return solicitud.OrdenId == caso.OrdenId && !solicitud.PagoIncierto && !solicitud.ConciliacionExcepcional &&
                estado is EstadoExpediente.NoEmitible or EstadoExpediente.EnDevolucion &&
                !await db.EmisionesSimuladas.AnyAsync(x => x.ExpedienteId == caso.ExpedienteId && x.Estado == EstadoEmisionSimulada.Publicada, ct);

        // A separate charge can be refunded while the remaining accredited charges are reconciled.
        var hecho = await db.HechosSolicitudes.AsNoTracking().SingleOrDefaultAsync(h =>
            h.Tipo == TipoHechoSolicitud.PagoConfirmado && h.Referencia == caso.CobroRef && h.ExpedienteId == caso.ExpedienteId &&
            h.OrdenId == caso.OrdenId && h.Resultado == "CONCILIACION_EXCEPCIONAL" &&
            h.Importe == caso.Importe && h.Moneda == caso.Moneda, ct);
        if (hecho is null || await EsDuplicadoOrdinarioAsync(caso.OrdenId, hecho.OcurridoUtc, caso.CobroRef, ct) ||
            caso.MotivoControlado is { } motivo && !await MotivoExcepcionalAcreditadoAsync(hecho, motivo, ct))
            return false;
        if (estado is EstadoExpediente.CerradaSinPago or EstadoExpediente.Devuelta or EstadoExpediente.Entregado)
            return true;
        if (solicitud.PagoConfirmadoUtc is { } pago)
            return await db.CobrosSatV2.AnyAsync(x => x.ExpedienteId == caso.ExpedienteId && x.OrdenId == solicitud.OrdenId &&
                x.FechaUtc == pago && x.Referencia != caso.CobroRef, ct);
        return estado == EstadoExpediente.PendientePago && solicitud.PagoConfirmadoUtc == null && solicitud.ConciliacionExcepcional &&
            solicitud.ReservaHastaUtc <= clock.GetUtcNow() &&
            (solicitud.OrdenId == null || solicitud.OrdenId == caso.OrdenId || !await db.OrdenesSatV2.AnyAsync(o =>
                o.Id == solicitud.OrdenId &&
                !(o.Cobro == null && (o.AusenciaAcreditada || o.Estado == EstadoOrdenSatV2.Pendiente && !solicitud.PagoIncierto)) &&
                !(o.Cobro != null && db.HechosSolicitudes.Any(h => h.Tipo == TipoHechoSolicitud.PagoConfirmado &&
                    h.Referencia == o.Cobro.Referencia && h.ExpedienteId == caso.ExpedienteId && h.OrdenId == o.Id &&
                    h.Resultado == "CONCILIACION_EXCEPCIONAL")), ct));
    }

    private Task<bool> MotivoExcepcionalAcreditadoAsync(HechoSolicitud cobro, MotivoDevolucionSat motivo, CancellationToken ct)
    {
        var hechos = db.HechosSolicitudes.Where(x => x.ExpedienteId == cobro.ExpedienteId);
        return motivo switch
        {
            MotivoDevolucionSat.CobroTardioSolicitudCerrada => hechos.AnyAsync(x =>
                x.Resultado == "APLICADO" && x.OcurridoUtc < cobro.OcurridoUtc &&
                ((x.Estado == EstadoExpediente.CerradaSinPago &&
                    (x.Tipo == TipoHechoSolicitud.AusenciaDefinitiva || x.Tipo == TipoHechoSolicitud.CancelacionCiudadana)) ||
                 (x.Estado == EstadoExpediente.Entregado && x.Tipo == TipoHechoSolicitud.Publicacion) ||
                 (x.Estado == EstadoExpediente.Devuelta && x.Tipo == TipoHechoSolicitud.DevolucionCompletada)), ct),
            MotivoDevolucionSat.CobroDuplicadoAcreditado => hechos.AnyAsync(x =>
                x.Tipo == TipoHechoSolicitud.PagoConfirmado && x.Referencia != cobro.Referencia &&
                (x.Resultado == "APLICADO" || x.Resultado == "CONCILIACION_EXCEPCIONAL"), ct),
            _ => Task.FromResult(false)
        };
    }

    private Task<bool> EsDuplicadoOrdinarioAsync(Guid orden, DateTimeOffset fecha, Guid referencia, CancellationToken ct) =>
        db.CobrosSatV2.AnyAsync(x => x.OrdenId == orden && (x.Referencia == referencia || x.FechaUtc == fecha) &&
            db.HechosSolicitudes.Any(h => h.Tipo == TipoHechoSolicitud.PagoConfirmado && h.Referencia == x.Referencia && h.Resultado == "APLICADO"), ct);

    private async Task<IDbContextTransaction?> BloquearAsync(Guid expediente, CancellationToken ct)
    {
        var propietario = await db.SolicitudesCiudadanas.AsNoTracking().Where(x => x.ExpedienteId == expediente)
            .Select(x => x.SolicitanteId).SingleOrDefaultAsync(ct);
        if (propietario is null) return null;
        var tx = await m03.LockAsync(AtencionPagadaService.DispatchLock, ct);
        try
        {
            await m03.BloquearSolicitanteAsync(propietario, ct);
            return tx;
        }
        catch
        {
            if (tx is not null) await tx.DisposeAsync();
            throw;
        }
    }

    private Task<DevolucionSatV2> CargarAsync(Guid id, CancellationToken ct) =>
        db.DevolucionesSatV2.Include(x => x.Codigos).Include(x => x.Solicitud).ThenInclude(x => x.Expediente).SingleAsync(x => x.Id == id, ct);

    private Task<bool> AutorizadoAsync(string actor, string rol, string permiso, CancellationToken ct)
    {
        var ahora = clock.GetUtcNow();
        return (from user in identity.Users
            join assigned in identity.UserRoles on user.Id equals assigned.UserId
            join role in identity.Roles on assigned.RoleId equals role.Id
            where user.Id == actor && role.Name == rol && !user.MunicipalDeshabilitado && !user.ActivacionMunicipalPendiente &&
                (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= ahora)
                && identity.UserClaims.Any(c => c.UserId == user.Id && c.ClaimType == PortalPolicies.TipoPermiso && c.ClaimValue == permiso)
            select user.Id).AnyAsync(ct);
    }

    private CodigoDevolucionSat Emitir(DevolucionSatV2 caso)
    {
        var chars = new char[24];
        chars[0] = '8';
        for (var i = 1; i < chars.Length; i++) chars[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        var codigo = new CodigoDevolucionSat { DevolucionId = caso.Id, Referencia = new(chars), VenceUtc = clock.GetUtcNow().AddDays(7) };
        caso.Codigos.Add(codigo);
        db.CodigosDevolucionSat.Add(codigo);
        return codigo;
    }

    private void CambiarSolicitud(SolicitudCiudadana solicitud, EstadoExpediente estado)
    {
        solicitud.Expediente.Estado = estado;
        solicitud.Expediente.FechaActualizacionUtc = clock.GetUtcNow();
        solicitud.Revision = Guid.NewGuid();
    }

    private async Task<ResultadoDevolucion?> RepetidoAsync(DevolucionSatV2 caso, Guid clave, string actor, string operacion, string huella, CancellationToken ct)
    {
        var previo = await db.EventosDevolucionSat.AsNoTracking().SingleOrDefaultAsync(x => x.DevolucionId == caso.Id && x.Clave == clave, ct);
        return previo is null ? null : previo.ActorId == actor && previo.Operacion == operacion && previo.Huella == huella
            ? new(operacion, caso.Id, caso.ExpedienteId) : new("CLAVE_EN_USO");
    }

    private async Task<ResultadoDevolucion> ConfirmarAsync(IDbContextTransaction tx, DevolucionSatV2 caso, string actor, Guid clave,
        Guid correlacion, string operacion, string huella, CancellationToken ct, string? motivo = null, string? evidencia = null, Guid? codigo = null)
    {
        caso.Revision = Guid.NewGuid();
        db.EventosDevolucionSat.Add(new() { DevolucionId = caso.Id, ActorId = actor, Clave = clave, Operacion = operacion,
            Huella = huella, Motivo = motivo, Evidencia = evidencia, CodigoId = codigo, Correlacion = correlacion, FechaUtc = clock.GetUtcNow() });
        db.AuditoriaLogs.Add(new() { ExpedienteId = caso.ExpedienteId, ActorId = PortalAuditMiddleware.PseudonimoActor(actor),
            CorrelationId = correlacion, Operacion = "M04.Devolucion", Recurso = "M04", CodigoError = operacion,
            Resultado = operacion switch { "RESERVADA" => ResultadoAuditoria.Pendiente, "Denegar" => ResultadoAuditoria.Rechazo,
                _ => ResultadoAuditoria.Exito }, FechaUtc = clock.GetUtcNow() });
        var aviso = operacion switch
        {
            "Autorizar" => (TipoAvisoTramite?)TipoAvisoTramite.DevolucionAutorizada,
            "Denegar" => TipoAvisoTramite.DevolucionDenegada,
            "COMPLETADA" => TipoAvisoTramite.DevolucionCompletada,
            _ => null
        };
        if (aviso is { } tipo)
        {
            var hecho = tipo == TipoAvisoTramite.DevolucionDenegada
                ? new Guid(SHA256.HashData(Encoding.ASCII.GetBytes($"{caso.Id:N}{clave:N}")).AsSpan(0, 16)) : caso.Id;
            avisos?.Registrar(caso.ExpedienteId, hecho, tipo, caso.Solicitud.SolicitanteId, correlacion);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(operacion, caso.Id, caso.ExpedienteId);
    }

    private static bool DatosValidos(string? motivo, string? evidencia, Guid clave, Guid correlacion) =>
        motivo is { Length: > 0 and <= 500 } && evidencia is { Length: > 0 and <= 1000 } && clave != Guid.Empty && correlacion != Guid.Empty;
    private static string Huella(string? motivo, string? evidencia, string? categoria = null) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            categoria is null ? new[] { motivo, evidencia } : new[] { motivo, evidencia, categoria }))));
    private static IQueryable<CasoDevolucion> Resumen(IQueryable<DevolucionSatV2> casos) => casos.Select(x =>
        new CasoDevolucion(x.Id, x.ExpedienteId, x.Revision, x.Estado, x.Excepcional, x.Importe, x.Moneda, x.CompletadaUtc, x.MotivoControlado));
    private static OrdenDevolucion VistaOrden(DevolucionSatV2 x, CodigoDevolucionSat codigo, Guid clave) =>
        new(new(x.Id, x.ExpedienteId, x.Revision, x.Estado, x.Excepcional, x.Importe, x.Moneda, x.CompletadaUtc, x.MotivoControlado),
            codigo.Referencia, codigo.VenceUtc, clave);
}
