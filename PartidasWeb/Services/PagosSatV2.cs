using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record OrdenSatVista(string Referencia, Guid ExpedienteId, decimal Importe, string Moneda,
    DateTimeOffset VenceUtc, EstadoOrdenSatV2 Estado, Guid? Comprobante, DateTimeOffset? FechaCobroUtc);

public sealed record ResultadoSat(string Codigo, OrdenSatVista? Orden = null)
{
    public bool Exito => Codigo is "ORDEN_DISPONIBLE" or "PAGO_CONFIRMADO" or "PAGO_INCIERTO"
        or "ORDEN_ANULADA" or "CONCILIACION_EXCEPCIONAL";
}

public sealed record OperacionSat(string Referencia, Guid ExpedienteId, decimal Importe, string Moneda,
    Guid Clave, Guid Correlacion, AccionSatV2 Accion);

public sealed record EstadoPagoVirtual(string Codigo, bool PuedePagar)
{
    public string Mensaje => Codigo switch
    {
        "PAGO_CONFIRMADO" => "Pago confirmado.",
        "PAGO_INCIERTO" => "El pago está en verificación. El cupo sigue reservado.",
        "CONCILIACION_EXCEPCIONAL" => "El pago está en conciliación.",
        "ACTA_SUSPENDIDA" => "El acta está suspendida.",
        "PENDIENTE" => "Pendiente de pago.",
        _ => "La reserva ya no está vigente."
    };
}

public sealed class PagosSatV2(AuditoriaDbContext db, SolicitudesCiudadanas m03, TimeProvider clock, RecibosSatSimulados recibos,
    IServiceScopeFactory scopes, ILogger<PagosSatV2> logger)
{
    public static string? LimpiarReferencia(string? input)
    {
        var value = input?.Trim();
        return value is { Length: 24 } && value.All(char.IsAsciiDigit) ? value : null;
    }

    public Task<OrdenSatVista?> ConsultarPropiaAsync(string propietario, string referencia, CancellationToken ct) =>
        Consultar(db.OrdenesSatV2.Where(x => !x.Solicitud.PagoVirtual && x.Solicitud.SolicitanteId == propietario && x.Referencia == referencia))
            .SingleOrDefaultAsync(ct);

    public Task<OrdenSatVista?> ConsultarCajaAsync(string referencia, CancellationToken ct) =>
        Consultar(db.OrdenesSatV2.Where(x => !x.Solicitud.PagoVirtual && x.Referencia == referencia)).SingleOrDefaultAsync(ct);

    public Task<OrdenSatVista?> ConsultarExpedientePropioAsync(string propietario, Guid expediente, CancellationToken ct) =>
        Consultar(db.OrdenesSatV2.Where(x => !x.Solicitud.PagoVirtual && x.ExpedienteId == expediente && x.Solicitud.SolicitanteId == propietario)
            .OrderByDescending(x => x.Vigente).ThenByDescending(x => x.EmitidaUtc)).FirstOrDefaultAsync(ct);

    public async Task<bool> EsPropioAsync(string propietario, Guid expediente, CancellationToken ct) =>
        await db.SolicitudesCiudadanas.AnyAsync(x => x.ExpedienteId == expediente && x.SolicitanteId == propietario, ct);

    public async Task<EstadoPagoVirtual?> EstadoVirtualAsync(string propietario, Guid expediente, CancellationToken ct)
    {
        var ahora = clock.GetUtcNow();
        var estado = await db.SolicitudesCiudadanas.AsNoTracking()
            .Where(x => x.ExpedienteId == expediente && x.SolicitanteId == propietario && x.PagoVirtual)
            .Select(x => new
            {
                Pagada = x.PagoConfirmadoUtc != null, x.ConciliacionExcepcional, x.PagoIncierto,
                Pendiente = x.Expediente.Estado == EstadoExpediente.PendientePago && x.Cupo != null && x.ReservaHastaUtc > ahora,
                Suspendida = db.ActasRegistrales.Any(a => a.ActaRegistralId == x.ActaRegistralId && a.Suspendida)
            }).SingleOrDefaultAsync(ct);
        if (estado is null) return null;
        if (estado.ConciliacionExcepcional) return new("CONCILIACION_EXCEPCIONAL", false);
        if (estado.Pagada) return new("PAGO_CONFIRMADO", false);
        if (estado.PagoIncierto) return new("PAGO_INCIERTO", false);
        if (estado.Suspendida) return new("ACTA_SUSPENDIDA", false);
        return estado.Pendiente ? new("PENDIENTE", true) : new("RESERVA_NO_VIGENTE", false);
    }

    public async Task<ResultadoSolicitud> CancelarPropiaAsync(string propietario, Guid expediente, Guid clave, Guid revision,
        Guid correlacion, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(propietario) || expediente == Guid.Empty || clave == Guid.Empty ||
            revision == Guid.Empty || correlacion == Guid.Empty)
            return new("CONFIRMACION_INVALIDA");

        await using var tx = await m03.LockAsync(propietario, ct);
        var solicitud = await db.SolicitudesCiudadanas.Include(x => x.Expediente).Include(x => x.Cupo)
            .SingleOrDefaultAsync(x => x.ExpedienteId == expediente && x.SolicitanteId == propietario, ct);
        if (solicitud is null)
            return new("RECURSO_NO_DISPONIBLE");

        var anterior = await db.HechosSolicitudes.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Tipo == TipoHechoSolicitud.CancelacionCiudadana && x.Referencia == clave, ct);
        if (anterior is not null)
            return anterior.ExpedienteId == expediente ? new("REINTENTO", expediente, anterior.Estado) : new("CLAVE_EN_USO");
        if (solicitud.Revision != revision)
            return new("CONFLICTO_CONCURRENCIA");
        if (solicitud.Expediente.Estado != EstadoExpediente.PendientePago || solicitud.Cupo is null ||
            solicitud.PagoConfirmadoUtc != null || solicitud.PagoIncierto || solicitud.ConciliacionExcepcional)
            return new("PAGO_NO_DESCARTADO");

        await m03.BloquearActaAsync(solicitud.ActaRegistralId, ct);
        var ordenes = await db.OrdenesSatV2.Include(x => x.Cobro).Where(x => x.ExpedienteId == expediente).ToListAsync(ct);
        var vinculada = ordenes.SingleOrDefault(x => x.Id == solicitud.OrdenId);
        // The simulated SAT is the sole writer. An untouched pending order or a definitively voided one can prove absence.
        if (solicitud.OrdenId.HasValue && vinculada is null ||
            ordenes.Any(x => x.Cobro != null || (x.Id == solicitud.OrdenId
                ? x.Estado != EstadoOrdenSatV2.Pendiente || !x.Vigente
                : x.Estado != EstadoOrdenSatV2.Anulada || x.Vigente || !x.AusenciaAcreditada)) ||
            await db.PagosSat.AnyAsync(x => x.ExpedienteId == expediente, ct) ||
            await db.HechosSolicitudes.AnyAsync(x => x.ExpedienteId == expediente && x.Tipo == TipoHechoSolicitud.PagoConfirmado, ct))
            return new("PAGO_NO_DESCARTADO");

        var ahora = clock.GetUtcNow();
        if (vinculada is not null)
        {
            vinculada.Estado = EstadoOrdenSatV2.Anulada;
            vinculada.Vigente = false;
            vinculada.AusenciaAcreditada = true;
        }
        var resultado = await m03.AplicarVinculadoAsync(new(expediente, TipoHechoSolicitud.CancelacionCiudadana,
            clave, solicitud.OrdenId, ahora, revision, correlacion), ct);
        if (!resultado.Exito)
            return resultado;
        db.AuditoriaLogs.Add(new()
        {
            ExpedienteId = expediente, CorrelationId = correlacion, FechaUtc = ahora, Recurso = "M04",
            Operacion = "M04.CancelacionCiudadana", ActorId = PortalAuditMiddleware.PseudonimoActor(propietario),
            Resultado = ResultadoAuditoria.Exito, CodigoError = "AUSENCIA_DEFINITIVA"
        });
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return resultado;
    }

    public async Task<ResultadoSat> EmitirAsync(string propietario, Guid expediente, Guid clave, Guid correlacion, CancellationToken ct)
    {
        if (clave == Guid.Empty || correlacion == Guid.Empty)
            return new("DATOS_INVALIDOS");
        if (!await EsPropioAsync(propietario, expediente, ct))
            return new("RECURSO_NO_DISPONIBLE");

        await using var tx = await m03.LockAsync(propietario, ct);
        var solicitud = await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == expediente)
            .Select(x => new { x.ActaRegistralId, x.PagoVirtual }).SingleAsync(ct);
        if (solicitud.PagoVirtual)
            return new("PAGO_VIRTUAL_REQUERIDO");
        await m03.BloquearActaAsync(solicitud.ActaRegistralId, ct);
        var existente = await Consultar(db.OrdenesSatV2.Where(x => x.ExpedienteId == expediente && (x.ClaveEmision == clave || x.Vigente))
            .OrderByDescending(x => x.ClaveEmision == clave)).FirstOrDefaultAsync(ct);
        if (existente is not null)
            return new("ORDEN_DISPONIBLE", existente);

        var (orden, error) = await CrearOrdenAsync(expediente, clave, correlacion, ct);
        if (orden is null)
            return new(error);
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return new("ORDEN_DISPONIBLE", Vista(orden));
    }

    private async Task<(OrdenSatV2? Orden, string Error)> CrearOrdenAsync(Guid expediente, Guid clave, Guid correlacion, CancellationToken ct)
    {
        var terms = await m03.CotizarAsync(expediente, correlacion, ct);
        if (terms is null || terms.Importe != SolicitudesCiudadanas.Tarifa || terms.Moneda != SolicitudesCiudadanas.Moneda ||
            await db.PagosSat.AnyAsync(x => x.ExpedienteId == expediente, ct))
            return (null, "ORDEN_NO_DISPONIBLE");
        var vence = await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == expediente).Select(x => x.ReservaHastaUtc).SingleAsync(ct);
        var orden = new OrdenSatV2
        {
            Id = Guid.NewGuid(), ExpedienteId = expediente, ClaveEmision = clave, Referencia = CrearReferencia(),
            Importe = terms.Importe, Moneda = terms.Moneda, EmitidaUtc = clock.GetUtcNow(), VenceUtc = vence
        };
        var vinculacion = await m03.AplicarVinculadoAsync(new(expediente, TipoHechoSolicitud.OrdenAsociada, orden.Id,
            orden.Id, orden.EmitidaUtc, terms.Revision, correlacion, terms.Importe, terms.Moneda), ct);
        if (!vinculacion.Exito)
            return (null, vinculacion.Codigo);
        db.OrdenesSatV2.Add(orden);
        return (orden, "");
    }

    public async Task<ResultadoSat> PagarVirtualAsync(string propietario, Guid expediente, Guid clave, Guid correlacion, CancellationToken ct)
    {
        if (clave == Guid.Empty || correlacion == Guid.Empty)
            return new("DATOS_INVALIDOS");
        if (!db.Database.IsRelational())
            return new("ALMACEN_NO_DISPONIBLE");

        OrdenSatV2 orden;
        await using (var tx = await m03.LockAsync(propietario, ct))
        {
            var solicitud = await db.SolicitudesCiudadanas.AsNoTracking()
                .SingleOrDefaultAsync(x => x.ExpedienteId == expediente && x.SolicitanteId == propietario && x.PagoVirtual, ct);
            if (solicitud is null)
                return new("RECURSO_NO_DISPONIBLE");
            await m03.BloquearActaAsync(solicitud.ActaRegistralId, ct);
            var existente = await db.OrdenesSatV2.Include(x => x.Cobro)
                .Where(x => x.ExpedienteId == expediente && (x.ClaveEmision == clave || x.Vigente))
                .OrderByDescending(x => x.ClaveEmision == clave).FirstOrDefaultAsync(ct);
            if (existente is null)
            {
                if (await m03.ActaSuspendidaAsync(solicitud.ActaRegistralId, ct))
                    return new("ACTA_SUSPENDIDA");
                var creacion = await CrearOrdenAsync(expediente, clave, correlacion, ct);
                if (creacion.Orden is null)
                    return new(creacion.Error);
                orden = creacion.Orden;

                var fecha = clock.GetUtcNow();
                if (fecha >= orden.VenceUtc)
                    return new("ORDEN_NO_DISPONIBLE");
                var transaccion = Guid.NewGuid();
                var evidencia = recibos.Verificar(recibos.Emitir(new(orden.Referencia, expediente, transaccion, orden.Importe, orden.Moneda, fecha)));
                if (evidencia != new ReciboSatSimulado(orden.Referencia, expediente, transaccion, orden.Importe, orden.Moneda, fecha))
                    return new("EVIDENCIA_INVALIDA");
                var pendiente = await AplicarAsync(orden, TipoHechoSolicitud.PagoIncierto, transaccion, fecha, correlacion, ct);
                if (!pendiente.Exito)
                    return new(pendiente.Codigo);
                orden.Estado = EstadoOrdenSatV2.Incierta;
                orden.Cobro = new() { OrdenId = orden.Id, ExpedienteId = expediente, Referencia = evidencia.Transaccion,
                    FechaUtc = evidencia.CobradoUtc, Correlacion = correlacion };
                db.AuditoriaLogs.Add(new() { ExpedienteId = expediente, ActorId = PortalAuditMiddleware.PseudonimoActor(propietario),
                    CorrelationId = correlacion, Operacion = "M04.PagoVirtual", Recurso = "M04",
                    CodigoError = "EVIDENCIA_PENDIENTE_DE_APLICAR", Resultado = ResultadoAuditoria.Pendiente, FechaUtc = fecha });
                await db.SaveChangesAsync(ct);
                await tx!.CommitAsync(ct);
            }
            else
            {
                orden = existente;
                if (orden.Estado != EstadoOrdenSatV2.Incierta)
                    return new(orden.Estado switch
                    {
                        EstadoOrdenSatV2.Pagada => "PAGO_CONFIRMADO",
                        EstadoOrdenSatV2.ConciliacionExcepcional => "CONCILIACION_EXCEPCIONAL",
                        EstadoOrdenSatV2.Anulada => "ORDEN_ANULADA",
                        _ => "ORDEN_NO_DISPONIBLE"
                    }, Vista(orden));
            }
        }
        db.ChangeTracker.Clear();
        return await RecuperarVirtualAsync(orden.Id, correlacion, ct);
    }

    internal async Task<ResultadoSat> RecuperarVirtualAsync(Guid id, Guid correlacion, CancellationToken ct)
    {
        var orden = await db.OrdenesSatV2.AsNoTracking().Where(o => o.Id == id && o.Solicitud.PagoVirtual)
            .Select(o => new { o.Referencia, o.ExpedienteId, o.Importe, o.Moneda,
                SinEvidencia = o.Estado == EstadoOrdenSatV2.Incierta && o.Cobro == null && !o.AusenciaAcreditada })
            .SingleOrDefaultAsync(ct);
        if (orden is null)
            return new("RECURSO_NO_DISPONIBLE");
        if (orden.SinEvidencia)
            return new("PAGO_INCIERTO");
        return await OperarAsync(
            new(orden.Referencia, orden.ExpedienteId, orden.Importe, orden.Moneda, id, correlacion, AccionSatV2.Conciliar), ct, virtualInterno: true);
    }

    public Task<ResultadoSat> OperarAsync(OperacionSat operacion, CancellationToken ct) =>
        OperarAsync(operacion, ct, virtualInterno: false);

    private async Task<ResultadoSat> OperarAsync(OperacionSat operacion, CancellationToken ct, bool virtualInterno)
    {
        var referencia = LimpiarReferencia(operacion.Referencia);
        if (referencia is null || operacion.Clave == Guid.Empty || operacion.Correlacion == Guid.Empty ||
            !Enum.IsDefined(operacion.Accion))
            return new("DATOS_INVALIDOS");
        var solicitud = await db.OrdenesSatV2.AsNoTracking().Where(x => x.Referencia == referencia && x.ExpedienteId == operacion.ExpedienteId)
            .Select(x => new { x.Solicitud.SolicitanteId, x.Solicitud.ActaRegistralId }).SingleOrDefaultAsync(ct);
        if (solicitud is null)
            return new("RECURSO_NO_DISPONIBLE");

        await using var tx = await m03.LockAsync(solicitud.SolicitanteId, ct);
        await m03.BloquearActaAsync(solicitud.ActaRegistralId, ct);
        var orden = await db.OrdenesSatV2.Include(x => x.Cobro).Include(x => x.Solicitud)
            .SingleAsync(x => x.Referencia == referencia && x.ExpedienteId == operacion.ExpedienteId, ct);
        if (orden.Solicitud.PagoVirtual && !virtualInterno && operacion.Accion != AccionSatV2.Vencer)
            return new("PAGO_VIRTUAL_REQUERIDO");
        if (orden.Importe != operacion.Importe || orden.Moneda != operacion.Moneda ||
            orden.Importe != orden.Solicitud.Importe || orden.Moneda != orden.Solicitud.Moneda)
            return new("TARIFA_NO_COINCIDE");
        var anterior = await db.EventosSatV2.AsNoTracking().SingleOrDefaultAsync(x => x.OrdenId == orden.Id && x.Clave == operacion.Clave, ct);
        if (anterior is not null)
            return anterior.Accion == operacion.Accion ? new(anterior.Resultado, Vista(orden)) : new("CLAVE_EN_USO");

        var resultado = await ProcesarAsync(orden, operacion, ct);
        if (resultado is not ("PAGO_CONFIRMADO" or "PAGO_INCIERTO" or "ORDEN_ANULADA" or "CONCILIACION_EXCEPCIONAL"))
            return new(resultado);
        db.EventosSatV2.Add(new EventoSatV2
        {
            OrdenId = orden.Id, Clave = operacion.Clave, Accion = operacion.Accion,
            Correlacion = operacion.Correlacion, Resultado = resultado, FechaUtc = clock.GetUtcNow()
        });
        if (virtualInterno)
            db.AuditoriaLogs.Add(new() { ExpedienteId = orden.ExpedienteId, ActorId = "M04",
                CorrelationId = operacion.Correlacion, Operacion = "M04.ConfirmarPagoVirtual", Recurso = "M04",
                CodigoError = resultado, Resultado = resultado == "CONCILIACION_EXCEPCIONAL" ? ResultadoAuditoria.Pendiente : ResultadoAuditoria.Exito,
                FechaUtc = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        if (resultado == "PAGO_CONFIRMADO")
            await DespachoAtencionPagada.IntentarAsync(scopes, logger, operacion.Correlacion, ct);
        return new(resultado, Vista(orden));
    }

    public async Task<ResultadoSat> RecibirEvidenciaTardiaAsync(string? comprobante, Guid correlacion, CancellationToken ct)
    {
        var recibo = recibos.Verificar(comprobante);
        if (recibo is null || correlacion == Guid.Empty || recibo.Transaccion == Guid.Empty ||
            recibo.CobradoUtc.Offset != TimeSpan.Zero || recibo.CobradoUtc > clock.GetUtcNow() ||
            LimpiarReferencia(recibo.ReferenciaOrden) is not { } referencia || referencia != recibo.ReferenciaOrden)
            return new("EVIDENCIA_INVALIDA");

        var solicitud = await db.OrdenesSatV2.AsNoTracking()
            .Where(x => x.Referencia == recibo.ReferenciaOrden && x.ExpedienteId == recibo.ExpedienteId)
            .Select(x => new { x.Solicitud.SolicitanteId, x.Solicitud.ActaRegistralId }).SingleOrDefaultAsync(ct);
        if (solicitud is null)
            return new("EVIDENCIA_INVALIDA");

        await using var tx = await m03.LockAsync(solicitud.SolicitanteId, ct);
        await m03.BloquearActaAsync(solicitud.ActaRegistralId, ct);
        var orden = await db.OrdenesSatV2.Include(x => x.Solicitud).Include(x => x.Cobro)
            .SingleAsync(x => x.Referencia == recibo.ReferenciaOrden && x.ExpedienteId == recibo.ExpedienteId, ct);
        if (recibo.CobradoUtc < orden.EmitidaUtc || recibo.Importe != orden.Importe || recibo.Moneda != orden.Moneda ||
            recibo.Importe != orden.Solicitud.Importe || recibo.Moneda != orden.Solicitud.Moneda)
            return new("EVIDENCIA_INVALIDA");

        var cobro = await db.CobrosSatV2.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Referencia == recibo.Transaccion, ct);
        if (cobro is not null && (cobro.OrdenId != orden.Id || cobro.FechaUtc != recibo.CobradoUtc))
            return new("REFERENCIA_EN_USO");

        if (orden.Estado != EstadoOrdenSatV2.Anulada && clock.GetUtcNow() < orden.VenceUtc)
            return new("EVIDENCIA_NO_TARDIA");

        var aplicado = await m03.AplicarVinculadoAsync(new(orden.ExpedienteId, TipoHechoSolicitud.PagoConfirmado,
            recibo.Transaccion, orden.Id, recibo.CobradoUtc, orden.Solicitud.Revision, correlacion,
            recibo.Importe, recibo.Moneda, EvidenciaHistoricaSat: true), ct);
        if (!aplicado.Exito)
            return new(aplicado.Codigo);

        // Existing financial entries are never replaced. The historical fact carries the receipt for reconciliation.
        if (tx is not null)
            await tx.CommitAsync(ct);
        return new(aplicado.Codigo == "CONCILIACION_EXCEPCIONAL" ? aplicado.Codigo : "PAGO_CONFIRMADO", Vista(orden));
    }

    private async Task<string> ProcesarAsync(OrdenSatV2 orden, OperacionSat op, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var suspendida = await m03.ActaSuspendidaAsync(orden.Solicitud.ActaRegistralId, ct);
        if (orden.Solicitud.ConciliacionExcepcional && orden.Estado == EstadoOrdenSatV2.Pendiente)
            return "OPERACION_NO_PERMITIDA";
        switch (op.Accion)
        {
            case AccionSatV2.Cobrar when orden.Estado == EstadoOrdenSatV2.Pagada:
                return "PAGO_CONFIRMADO";
            case AccionSatV2.Cobrar or AccionSatV2.SimularCobroIncierto or AccionSatV2.SimularSinCobroIncierto
                when orden.Estado == EstadoOrdenSatV2.Pendiente && now < orden.VenceUtc:
                if (suspendida)
                    return "ACTA_SUSPENDIDA";
                if (op.Accion == AccionSatV2.Cobrar)
                {
                    if (orden.Solicitud.PagoIncierto || orden.Solicitud.ConciliacionExcepcional ||
                        orden.Solicitud.OrdenId != orden.Id)
                        return "OPERACION_NO_PERMITIDA";
                    return await ConfirmarAsync(orden, NuevoCobro(orden, op, now), op.Correlacion, ct);
                }
                var incierto = await AplicarAsync(orden, TipoHechoSolicitud.PagoIncierto, Guid.NewGuid(), now, op.Correlacion, ct);
                if (!incierto.Exito)
                    return incierto.Codigo;
                if (op.Accion == AccionSatV2.SimularCobroIncierto)
                    orden.Cobro = NuevoCobro(orden, op, now);
                else
                    orden.AusenciaAcreditada = true;
                orden.Estado = EstadoOrdenSatV2.Incierta;
                return "PAGO_INCIERTO";
            case AccionSatV2.Conciliar when orden.Estado == EstadoOrdenSatV2.Incierta && orden.Cobro is { } cobro:
                return await ConfirmarAsync(orden, cobro, op.Correlacion, ct);
            case AccionSatV2.Conciliar or AccionSatV2.Anular or AccionSatV2.Vencer:
                if (orden.Cobro is not null ||
                    (suspendida && await db.PagosSat.AnyAsync(x => x.ExpedienteId == orden.ExpedienteId, ct)) ||
                    (op.Accion == AccionSatV2.Vencer && now < orden.VenceUtc && !suspendida) ||
                    (op.Accion == AccionSatV2.Conciliar && orden.Estado != EstadoOrdenSatV2.Incierta) ||
                    (orden.Estado != EstadoOrdenSatV2.Pendiente &&
                        !(orden.Estado == EstadoOrdenSatV2.Incierta && orden.AusenciaAcreditada && op.Accion != AccionSatV2.Vencer)) ||
                    (orden.Solicitud.PagoIncierto && !(orden.Estado == EstadoOrdenSatV2.Incierta && orden.AusenciaAcreditada)))
                    return "OPERACION_NO_PERMITIDA";
                // The local simulator is the sole writer. An unattempted order has no debit;
                // an uncertain attempt needs an explicit authoritative no-debit result.
                var tipo = now < orden.VenceUtc && !suspendida ? TipoHechoSolicitud.OrdenAnulada : TipoHechoSolicitud.AusenciaDefinitiva;
                var cierre = await AplicarAsync(orden, tipo, Guid.NewGuid(), now, op.Correlacion, ct);
                if (!cierre.Exito)
                    return cierre.Codigo;
                orden.Estado = EstadoOrdenSatV2.Anulada;
                orden.Vigente = false;
                orden.AusenciaAcreditada = true;
                return "ORDEN_ANULADA";
            default:
                return "OPERACION_NO_PERMITIDA";
        }
    }

    public async Task<bool> CerrarSinOrdenAsync(Guid expediente, Guid correlacion, CancellationToken ct)
    {
        var owner = await db.SolicitudesCiudadanas.AsNoTracking().Where(x => x.ExpedienteId == expediente)
            .Select(x => x.SolicitanteId).SingleOrDefaultAsync(ct);
        if (owner is null)
            return false;
        await using var tx = await m03.LockAsync(owner, ct);
        var solicitud = await db.SolicitudesCiudadanas.Include(x => x.Cupo).SingleAsync(x => x.ExpedienteId == expediente, ct);
        await m03.BloquearActaAsync(solicitud.ActaRegistralId, ct);
        var now = clock.GetUtcNow();
        if (solicitud.Cupo is null || solicitud.PagoIncierto || solicitud.ConciliacionExcepcional ||
            solicitud.OrdenId is not null || now < solicitud.ReservaHastaUtc && !await m03.ActaSuspendidaAsync(solicitud.ActaRegistralId, ct) ||
            await db.PagosSat.AnyAsync(x => x.ExpedienteId == expediente, ct) ||
            await db.OrdenesSatV2.AnyAsync(x => x.ExpedienteId == expediente && (x.Vigente || x.Cobro != null), ct))
            return false;
        var closed = await m03.AplicarVinculadoAsync(new(expediente, TipoHechoSolicitud.AusenciaDefinitiva, Guid.NewGuid(), null,
            now, solicitud.Revision, correlacion), ct);
        if (closed.Exito && tx is not null)
            await tx.CommitAsync(ct);
        return closed.Exito;
    }

    private async Task<string> ConfirmarAsync(OrdenSatV2 orden, CobroSatV2 cobro, Guid correlacion, CancellationToken ct)
    {
        var pago = await AplicarAsync(orden, TipoHechoSolicitud.PagoConfirmado, cobro.Referencia, cobro.FechaUtc, correlacion, ct);
        if (!pago.Exito)
            return pago.Codigo;
        orden.Cobro = cobro;
        orden.Estado = pago.Codigo == "CONCILIACION_EXCEPCIONAL" ? EstadoOrdenSatV2.ConciliacionExcepcional : EstadoOrdenSatV2.Pagada;
        return orden.Estado == EstadoOrdenSatV2.Pagada ? "PAGO_CONFIRMADO" : "CONCILIACION_EXCEPCIONAL";
    }

    private Task<ResultadoSolicitud> AplicarAsync(OrdenSatV2 orden, TipoHechoSolicitud tipo, Guid referencia,
        DateTimeOffset fecha, Guid correlacion, CancellationToken ct) =>
        m03.AplicarVinculadoAsync(new(orden.ExpedienteId, tipo, referencia, orden.Id, fecha,
            orden.Solicitud.Revision, correlacion, tipo == TipoHechoSolicitud.PagoConfirmado ? orden.Importe : null,
            tipo == TipoHechoSolicitud.PagoConfirmado ? orden.Moneda : null), ct);

    private static CobroSatV2 NuevoCobro(OrdenSatV2 orden, OperacionSat op, DateTimeOffset ahora) => new()
    {
        OrdenId = orden.Id, ExpedienteId = orden.ExpedienteId, Referencia = Guid.NewGuid(), FechaUtc = ahora,
        Correlacion = op.Correlacion
    };

    private static string CrearReferencia() => string.Concat(Enumerable.Range(0, 12)
        .Select(_ => RandomNumberGenerator.GetInt32(100).ToString("D2", CultureInfo.InvariantCulture)));

    private static IQueryable<OrdenSatVista> Consultar(IQueryable<OrdenSatV2> query) => query.AsNoTracking()
        .Select(x => new OrdenSatVista(x.Referencia, x.ExpedienteId, x.Importe, x.Moneda, x.VenceUtc, x.Estado,
            x.Cobro == null || x.Estado == EstadoOrdenSatV2.Incierta ? null : x.Cobro.Referencia,
            x.Cobro == null || x.Estado == EstadoOrdenSatV2.Incierta ? null : x.Cobro.FechaUtc));

    private static OrdenSatVista Vista(OrdenSatV2 x) => new(x.Referencia, x.ExpedienteId, x.Importe, x.Moneda, x.VenceUtc,
        x.Estado, x.Estado == EstadoOrdenSatV2.Incierta ? null : x.Cobro?.Referencia,
        x.Estado == EstadoOrdenSatV2.Incierta ? null : x.Cobro?.FechaUtc);
}
