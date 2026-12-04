using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record CotizacionSolicitud(Guid ExpedienteId, decimal Importe, string Moneda, Guid ClaveIdempotencia,
    Guid Correlacion, Guid Revision, string Concepto);

public sealed record HechoVerificadoSolicitud(Guid ExpedienteId, TipoHechoSolicitud Tipo, Guid Referencia, Guid? OrdenId,
    DateTimeOffset OcurridoUtc, Guid Revision, Guid Correlacion, decimal? Importe = null, string? Moneda = null,
    bool EvidenciaHistoricaSat = false);

public sealed record ResultadoSolicitud(string Codigo, Guid? ExpedienteId = null, EstadoExpediente? Estado = null)
{
    public bool Exito => Codigo is "CREADA" or "REINTENTO" or "APLICADO" or "CONCILIACION_EXCEPCIONAL";
}

public sealed class SolicitudesCiudadanas(AuditoriaDbContext db, TimeProvider clock, PortalAuditWriter audit, AvisosOperativos? avisos = null,
    RegistryCatalogOptions? catalogo = null)
{
    public const decimal Tarifa = 13.40m;
    public const string Moneda = "PEN";
    internal static readonly TimeSpan Reserva = TimeSpan.FromMinutes(15);
    public static TimeSpan PlazoAtencion { get; } = TimeSpan.FromHours(48);
    public const int MaxCupos = 3;

    public static string MostrarImporte(decimal importe, string? moneda)
    {
        var cantidad = importe.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        return moneda == Moneda ? $"S/ {cantidad}" : $"{cantidad} {moneda}".TrimEnd();
    }

    public DateTimeOffset AhoraUtc => clock.GetUtcNow();

    public async Task<int> CuposDisponiblesAsync(string propietario, CancellationToken ct) =>
        MaxCupos - await db.CuposSolicitudes.AsNoTracking().CountAsync(x => x.SolicitanteId == propietario, ct);

    private IQueryable<Guid> ExpedientesConDevolucionPendiente => db.DevolucionesSatV2
        .Where(x => x.Estado == EstadoDevolucionSat.Evaluacion || x.Estado == EstadoDevolucionSat.Autorizada ||
            x.Estado == EstadoDevolucionSat.EnEjecucion)
        .Select(x => x.ExpedienteId);

    public async Task<HomeDashboardViewModel> InicioAsync(string propietario, CancellationToken ct, string? claveLegada = null)
    {
        var propias = db.SolicitudesCiudadanas.AsNoTracking().Where(x => x.SolicitanteId == propietario);
        var devoluciones = ExpedientesConDevolucionPendiente.Select(x => (Guid?)x).Distinct();
        var estados = from solicitud in propias
                      join pendiente in devoluciones on (Guid?)solicitud.ExpedienteId equals pendiente into pendientes
                      from pendiente in pendientes.DefaultIfEmpty()
                      select new
                      {
                          solicitud.Expediente.Estado,
                          OcupaCupo = solicitud.Cupo != null,
                          PendienteFinanciero = pendiente.HasValue || solicitud.PagoIncierto || solicitud.ConciliacionExcepcional
                      };
        var recientes = propias.Select(x => new { x.ExpedienteId, x.Expediente.TipoActa, x.Expediente.Estado, x.Expediente.FechaActualizacionUtc });
        if (claveLegada is not null)
        {
            var legados = MvcWorkflowServices.ExpedientesLegados(db, claveLegada);
            estados = estados.Concat(legados.Select(x => new { x.Estado, OcupaCupo = false, PendienteFinanciero = false }));
            recientes = recientes.Concat(legados.Select(x => new { x.ExpedienteId, x.TipoActa, x.Estado, x.FechaActualizacionUtc }));
        }
        var totales = await estados.GroupBy(_ => 1).Select(grupo => new
        {
            CuposOcupados = grupo.Count(x => x.OcupaCupo),
            Activos = grupo.Count(x => x.OcupaCupo || x.PendienteFinanciero ||
                ExpedienteSummaryViewModel.EstadosActivos.Contains(x.Estado)),
            Entregadas = grupo.Count(x => x.Estado == EstadoExpediente.Entregado)
        }).SingleOrDefaultAsync(ct);

        return new HomeDashboardViewModel
        {
            CuposDisponibles = MaxCupos - (totales?.CuposOcupados ?? 0),
            TramitesActivos = totales?.Activos ?? 0,
            PartidasEntregadas = totales?.Entregadas ?? 0,
            SolicitudesRecientes = await recientes.OrderByDescending(x => x.FechaActualizacionUtc)
                .ThenByDescending(x => x.ExpedienteId).Take(3)
                .Select(x => new ActividadCiudadanaViewModel(x.ExpedienteId, x.TipoActa, x.Estado, x.FechaActualizacionUtc))
                .ToListAsync(ct)
        };
    }

    public Task<List<ExpedienteSummaryViewModel>> ConsultarAsync(string solicitante, Guid? id, CancellationToken ct, int? limite = null)
    {
        var solicitudes = db.SolicitudesCiudadanas.AsNoTracking()
            .Where(x => x.SolicitanteId == solicitante && (!id.HasValue || x.ExpedienteId == id))
            .OrderByDescending(x => x.Expediente.FechaActualizacionUtc)
            .ThenByDescending(x => x.ExpedienteId);
        var acotadas = limite is { } maximo ? solicitudes.Take(maximo) : solicitudes;
        return acotadas.Select(x => new ExpedienteSummaryViewModel(x.ExpedienteId, x.Expediente.NumeroExpediente, x.Expediente.TipoActa,
                x.Expediente.Estado, x.Expediente.FechaActualizacionUtc,
                x.Expediente.Estado == EstadoExpediente.PendientePago ? x.ReservaHastaUtc : null,
                x.PlazoHastaUtc, x.Importe, x.Moneda, x.PagoIncierto || x.ConciliacionExcepcional,
                catalogo != null && catalogo.FictionalCitizenSearch
                    ? db.ActasRegistrales.Where(a => a.ActaRegistralId == x.ActaRegistralId && a.VisibleEnConsulta && !a.Suspendida)
                        .Select(a => a.TipoActa == TipoActa.Matrimonio && a.TitularSecundario != null
                            ? a.TitularPrincipal + " y " + a.TitularSecundario : a.TitularPrincipal).FirstOrDefault()
                    : null, x.Revision, x.Cupo != null,
                ExpedientesConDevolucionPendiente.Contains(x.ExpedienteId),
                db.HechosSolicitudes.Where(h => h.ExpedienteId == x.ExpedienteId && h.Estado == EstadoExpediente.CerradaSinPago &&
                    (h.Tipo == TipoHechoSolicitud.AusenciaDefinitiva || h.Tipo == TipoHechoSolicitud.CancelacionCiudadana))
                    .Max(h => (DateTimeOffset?)h.OcurridoUtc),
                db.EmisionesSimuladas.Where(e => e.ExpedienteId == x.ExpedienteId && e.Estado == EstadoEmisionSimulada.Publicada)
                    .Select(e => e.PublicadaUtc).FirstOrDefault(),
                db.DevolucionesSatV2.Any(d => d.ExpedienteId == x.ExpedienteId)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<HitoSolicitudViewModel>> HistorialAsync(string solicitante, Guid id, CancellationToken ct)
    {
        var created = await db.SolicitudesCiudadanas.AsNoTracking()
            .Where(x => x.SolicitanteId == solicitante && x.ExpedienteId == id)
            .Select(x => (DateTimeOffset?)x.Expediente.FechaCreacionUtc).SingleOrDefaultAsync(ct);
        if (created is null)
            return [];
        var hechos = await db.HechosSolicitudes.AsNoTracking().Where(x => x.ExpedienteId == id && x.Tipo != TipoHechoSolicitud.OrdenAsociada)
            .OrderBy(x => x.OcurridoUtc).ThenBy(x => x.Referencia)
            .Select(x => new HitoSolicitudViewModel(x.Estado, x.OcurridoUtc,
                x.Tipo == TipoHechoSolicitud.PagoIncierto || x.Resultado == "CONCILIACION_EXCEPCIONAL", x.Tipo, null)).ToListAsync(ct);
        hechos.Insert(0, new(EstadoExpediente.PendientePago, created.Value));
        hechos.AddRange(await db.EvaluacionesImposibilidadEmision.AsNoTracking()
            .Where(x => x.ExpedienteId == id && x.Estado == EstadoImposibilidadEmision.Confirmada && x.DecisionUtc.HasValue)
            .OrderBy(x => x.Id)
            .Select(x => new HitoSolicitudViewModel(EstadoExpediente.NoEmitible, x.DecisionUtc!.Value,
                false, null, HitoComplementario.ImposibilidadConfirmada)).ToListAsync(ct));
        hechos.AddRange(await (from evento in db.EventosDevolucionSat.AsNoTracking()
                               join caso in db.DevolucionesSatV2.AsNoTracking() on evento.DevolucionId equals caso.Id
                               where caso.ExpedienteId == id && evento.Operacion == "Autorizar"
                               orderby evento.DevolucionId, evento.Clave
                               select new HitoSolicitudViewModel(EstadoExpediente.EnDevolucion, evento.FechaUtc,
                                   false, null, HitoComplementario.DevolucionAutorizada)).ToListAsync(ct));
        return hechos.OrderBy(x => x.FechaUtc).ThenBy(x => x.OrdenEnEmpate).ToList();
    }

    public async Task<ResultadoSolicitud> CrearAsync(string solicitante, Guid actaId, Guid clave, bool confirmada,
        CancellationToken ct, Guid? correlacion = null, byte[]? versionEsperada = null)
    {
        if (!confirmada || clave == Guid.Empty || actaId == Guid.Empty || string.IsNullOrWhiteSpace(solicitante) || solicitante.Length > 450)
            return new("CONFIRMACION_INVALIDA");

        await using var transaction = await LockAsync(solicitante, ct);
        var anterior = await db.SolicitudesCiudadanas.AsNoTracking().SingleOrDefaultAsync(
            x => x.SolicitanteId == solicitante && x.ClaveIdempotencia == clave, ct);
        if (anterior is not null)
            return anterior.ActaRegistralId == actaId
                ? new("REINTENTO", anterior.ExpedienteId)
                : new("CLAVE_EN_USO");

        await BloquearActaAsync(actaId, ct);
        var acta = await db.ActasRegistrales.AsNoTracking().Where(x => x.ActaRegistralId == actaId && x.VisibleEnConsulta && !x.Suspendida)
            .Select(x => new { x.TipoActa, x.RowVersion }).SingleOrDefaultAsync(ct);
        if (acta is null || versionEsperada is not null && !acta.RowVersion.SequenceEqual(versionEsperada))
            return new("ACTA_NO_ELEGIBLE");

        var cupos = await db.CuposSolicitudes.AsNoTracking().Where(x => x.SolicitanteId == solicitante)
            .Select(x => new { x.ActaRegistralId, x.Posicion }).ToListAsync(ct);
        if (cupos.Any(x => x.ActaRegistralId == actaId))
            return new("SOLICITUD_ACTIVA_DUPLICADA");
        var posicion = Enumerable.Range(1, MaxCupos).Except(cupos.Select(x => x.Posicion)).FirstOrDefault();
        if (posicion == 0)
            return new("CUPO_AGOTADO");

        var now = clock.GetUtcNow();
        var expediente = new Expediente
        {
            CiudadanoId = solicitante, ActaRegistralId = actaId, TipoActa = acta.TipoActa,
            Estado = EstadoExpediente.PendientePago, FechaCreacionUtc = now, FechaActualizacionUtc = now
        };
        expediente.NumeroExpediente = $"V2-{expediente.ExpedienteId:N}";
        db.SolicitudesCiudadanas.Add(new SolicitudCiudadana
        {
            PagoVirtual = true,
            Expediente = expediente, SolicitanteId = solicitante, ActaRegistralId = actaId,
            ClaveIdempotencia = clave, Copias = 1, Importe = Tarifa, Moneda = Moneda, ReservaHastaUtc = now + Reserva,
            Cupo = new CupoSolicitud { SolicitanteId = solicitante, ActaRegistralId = actaId, Posicion = posicion }
        });
        avisos?.Registrar(expediente.ExpedienteId, expediente.ExpedienteId, TipoAvisoTramite.SolicitudRegistrada,
            solicitante, correlacion ?? Guid.NewGuid());
        await db.SaveChangesAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
        return new("CREADA", expediente.ExpedienteId, expediente.Estado);
    }

    public Task<CotizacionSolicitud?> CotizarAsync(Guid expediente, Guid correlacion, CancellationToken ct) =>
        db.SolicitudesCiudadanas.AsNoTracking()
            .Where(x => x.ExpedienteId == expediente && x.Cupo != null && x.Expediente.Estado == EstadoExpediente.PendientePago
                && x.OrdenId == null && !x.PagoIncierto && !x.ConciliacionExcepcional && x.ReservaHastaUtc > clock.GetUtcNow() &&
                !db.ActasRegistrales.Any(a => a.ActaRegistralId == x.ActaRegistralId && a.Suspendida))
            .Select(x => new CotizacionSolicitud(expediente, x.Importe, x.Moneda, x.ClaveIdempotencia, correlacion, x.Revision, "COPIA_PARTIDA"))
            .SingleOrDefaultAsync(ct);

    public async Task<ResultadoSolicitud> AplicarAsync(HechoVerificadoSolicitud hecho, CancellationToken ct)
    {
        ResultadoSolicitud resultado;
        try
        {
            resultado = await AplicarEnTransaccionAsync(hecho, ct);
        }
        catch (Exception)
        {
            await AuditarHechoAsync(hecho, ResultadoAuditoria.Error, "ERROR_TRANSICION");
            throw;
        }
        var categoria = resultado.Codigo == "CONCILIACION_EXCEPCIONAL" ? ResultadoAuditoria.Pendiente
            : resultado.Exito ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo;
        await AuditarHechoAsync(hecho, categoria, resultado.Codigo, resultado.ExpedienteId);
        return resultado;
    }

    internal Task<ResultadoSolicitud> AplicarVinculadoAsync(HechoVerificadoSolicitud hecho, CancellationToken ct)
    {
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("El hecho financiero requiere la transacción de la solicitud.");
        return AplicarEnTransaccionAsync(hecho, ct, compartida: true);
    }

    private async Task<ResultadoSolicitud> AplicarEnTransaccionAsync(HechoVerificadoSolicitud hecho, CancellationToken ct, bool compartida = false)
    {
        if (hecho.EvidenciaHistoricaSat && (!compartida || hecho.Tipo != TipoHechoSolicitud.PagoConfirmado))
            return new("HECHO_INVALIDO");

        if (hecho.Referencia == Guid.Empty || hecho.OrdenId == Guid.Empty || hecho.Correlacion == Guid.Empty ||
            (hecho.OrdenId is null && hecho.Tipo is not (TipoHechoSolicitud.AusenciaDefinitiva or TipoHechoSolicitud.PagoIncierto or
                TipoHechoSolicitud.CancelacionCiudadana)) ||
            !Enum.IsDefined(hecho.Tipo) || hecho.OcurridoUtc > clock.GetUtcNow())
            return new("HECHO_INVALIDO");

        var solicitante = await db.SolicitudesCiudadanas.AsNoTracking().Where(x => x.ExpedienteId == hecho.ExpedienteId)
            .Select(x => x.SolicitanteId).SingleOrDefaultAsync(ct);
        if (solicitante is null)
            return new("RECURSO_NO_DISPONIBLE");

        await using var transaction = compartida ? null : await LockAsync(solicitante, ct);
        if (db.Database.CurrentTransaction is not null)
        {
            if (hecho.OrdenId is { } orden)
                await AdquirirBloqueoAsync($"M03:Orden:{orden:N}", ct);
            await AdquirirBloqueoAsync($"M03:Hecho:{hecho.Tipo}:{hecho.Referencia:N}", ct);
        }
        var solicitud = await db.SolicitudesCiudadanas.Include(x => x.Expediente).Include(x => x.Cupo)
            .SingleAsync(x => x.ExpedienteId == hecho.ExpedienteId, ct);
        var previo = await db.HechosSolicitudes.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Tipo == hecho.Tipo && x.Referencia == hecho.Referencia, ct);
        if (previo is not null)
            return previo.ExpedienteId == hecho.ExpedienteId && previo.OrdenId == hecho.OrdenId &&
                previo.OcurridoUtc == hecho.OcurridoUtc && previo.Importe == hecho.Importe && previo.Moneda == hecho.Moneda
                ? new(previo.Resultado, previo.ExpedienteId, previo.Estado) : new("REFERENCIA_EN_USO");

        if (hecho.OcurridoUtc < solicitud.Expediente.FechaCreacionUtc)
            return new("HECHO_INVALIDO");
        if (hecho.Tipo is not (TipoHechoSolicitud.OrdenAsociada or TipoHechoSolicitud.DevolucionCompletada) &&
            !hecho.EvidenciaHistoricaSat && hecho.OrdenId != solicitud.OrdenId)
            return new("ORDEN_NO_VINCULADA");
        if (hecho.Tipo is TipoHechoSolicitud.OrdenAsociada or TipoHechoSolicitud.PagoConfirmado)
        {
            if (hecho.Importe != solicitud.Importe || hecho.Moneda != solicitud.Moneda)
                return new("TARIFA_NO_COINCIDE");
        }
        else if (hecho.Importe is not null || hecho.Moneda is not null)
            return new("HECHO_INVALIDO");

        // An authentic payment after closure/expiry is evidence even with a superseded revision.
        var estado = solicitud.Expediente.Estado;
        var confirmacionExcepcional = hecho.Tipo == TipoHechoSolicitud.PagoConfirmado && (hecho.EvidenciaHistoricaSat || estado == EstadoExpediente.CerradaSinPago ||
            estado == EstadoExpediente.PendientePago && (clock.GetUtcNow() >= solicitud.ReservaHastaUtc || solicitud.ConciliacionExcepcional));
        if (!confirmacionExcepcional && hecho.Revision != solicitud.Revision)
            return new("CONFLICTO_CONCURRENCIA");

        var codigo = "APLICADO";
        var pendiente = estado == EstadoExpediente.PendientePago && solicitud.Cupo is not null;
        var ahora = clock.GetUtcNow();
        var suspendida = hecho.Tipo is (TipoHechoSolicitud.OrdenAsociada or TipoHechoSolicitud.AusenciaDefinitiva or
            TipoHechoSolicitud.PagoConfirmado or TipoHechoSolicitud.Publicacion) && await ActaSuspendidaAsync(solicitud.ActaRegistralId, ct);
        switch (hecho.Tipo)
        {
            case TipoHechoSolicitud.OrdenAsociada when pendiente && !suspendida && solicitud.OrdenId is null &&
                !solicitud.PagoIncierto && !solicitud.ConciliacionExcepcional && clock.GetUtcNow() < solicitud.ReservaHastaUtc:
                if (await db.SolicitudesCiudadanas.AnyAsync(x => x.OrdenId == hecho.OrdenId, ct))
                    return new("ORDEN_EN_USO");
                solicitud.OrdenId = hecho.OrdenId;
                break;
            case TipoHechoSolicitud.PagoIncierto when pendiente:
                solicitud.PagoIncierto = true;
                break;
            case TipoHechoSolicitud.OrdenAnulada when compartida && pendiente && !solicitud.ConciliacionExcepcional &&
                ahora < solicitud.ReservaHastaUtc:
                solicitud.OrdenId = null;
                solicitud.PagoIncierto = false;
                break;
            case TipoHechoSolicitud.AusenciaDefinitiva when pendiente && !solicitud.ConciliacionExcepcional &&
                (hecho.OcurridoUtc >= solicitud.ReservaHastaUtc || compartida && suspendida):
            case TipoHechoSolicitud.CancelacionCiudadana when compartida && pendiente && solicitud.PagoConfirmadoUtc == null &&
                !solicitud.PagoIncierto && !solicitud.ConciliacionExcepcional:
                solicitud.PagoIncierto = false;
                Finalizar(solicitud, EstadoExpediente.CerradaSinPago);
                break;
            case TipoHechoSolicitud.PagoConfirmado when confirmacionExcepcional:
                solicitud.ConciliacionExcepcional = true;
                codigo = "CONCILIACION_EXCEPCIONAL";
                break;
            case TipoHechoSolicitud.PagoConfirmado when pendiente:
                solicitud.PagoIncierto = false;
                solicitud.PagoConfirmadoUtc = hecho.OcurridoUtc.ToUniversalTime();
                solicitud.PlazoHastaUtc = solicitud.PagoConfirmadoUtc + PlazoAtencion;
                solicitud.Expediente.Estado = EstadoExpediente.Pagada;
                avisos?.Registrar(hecho.ExpedienteId, hecho.Referencia, TipoAvisoTramite.PagoConfirmado, solicitante, hecho.Correlacion);
                if (suspendida)
                    CatalogoRegistral.Auditar(db, solicitud.ActaRegistralId, new(hecho.Correlacion, null),
                        "REVISION_REGISTRAL_PENDIENTE", null, hecho.ExpedienteId);
                break;
            case TipoHechoSolicitud.Publicacion when compartida && estado == EstadoExpediente.Preparacion &&
                solicitud.Cupo is not null && !suspendida && !solicitud.PagoIncierto && !solicitud.ConciliacionExcepcional &&
                db.EmisionesSimuladas.Local.Any(x => x.ExpedienteId == solicitud.ExpedienteId && x.Id == hecho.Referencia &&
                    x.Estado == EstadoEmisionSimulada.Publicada && x.PublicadaUtc == hecho.OcurridoUtc &&
                    x.ArchivoRef != null && x.HashFinal != null && x.Bytes > 0):
                Finalizar(solicitud, EstadoExpediente.Entregado);
                avisos?.Registrar(hecho.ExpedienteId, hecho.Referencia, TipoAvisoTramite.DocumentoDisponible, solicitante, hecho.Correlacion);
                break;
            case TipoHechoSolicitud.DevolucionCompletada when compartida &&
                db.DevolucionesSatV2.Local.SingleOrDefault(x => x.Id == hecho.Referencia && x.ExpedienteId == solicitud.ExpedienteId &&
                    x.OrdenId == hecho.OrdenId && x.Estado == EstadoDevolucionSat.Completada && x.CompletadaUtc == hecho.OcurridoUtc) is { } devolucion:
                if (!devolucion.Excepcional && estado == EstadoExpediente.EnDevolucion)
                    Finalizar(solicitud, EstadoExpediente.Devuelta);
                else if (devolucion.Excepcional && solicitud.ConciliacionExcepcional)
                {
                    var pendienteConciliacion = await db.HechosSolicitudes.AnyAsync(x => x.ExpedienteId == hecho.ExpedienteId &&
                        x.Tipo == TipoHechoSolicitud.PagoConfirmado && x.Resultado == "CONCILIACION_EXCEPCIONAL" && x.Referencia != devolucion.CobroRef &&
                        !db.DevolucionesSatV2.Any(d => d.CobroRef == x.Referencia && d.Estado == EstadoDevolucionSat.Completada), ct);
                    if (!pendienteConciliacion)
                    {
                        solicitud.ConciliacionExcepcional = false;
                        if (estado == EstadoExpediente.PendientePago && solicitud.PagoConfirmadoUtc == null)
                        {
                            solicitud.PagoIncierto = false;
                            Finalizar(solicitud, EstadoExpediente.Devuelta);
                        }
                    }
                }
                else if (!devolucion.Excepcional || estado is not (EstadoExpediente.CerradaSinPago or EstadoExpediente.Devuelta or EstadoExpediente.Entregado))
                    return new("TRANSICION_NO_PERMITIDA");
                break;
            default:
                return new("TRANSICION_NO_PERMITIDA");
        }

        solicitud.Revision = Guid.NewGuid();
        solicitud.Expediente.FechaActualizacionUtc = clock.GetUtcNow();
        db.HechosSolicitudes.Add(new HechoSolicitud
        {
            Tipo = hecho.Tipo, Referencia = hecho.Referencia, ExpedienteId = hecho.ExpedienteId, OrdenId = hecho.OrdenId,
            OcurridoUtc = hecho.OcurridoUtc.ToUniversalTime(), Importe = hecho.Importe, Moneda = hecho.Moneda,
            Correlacion = hecho.Correlacion, Resultado = codigo, Estado = solicitud.Expediente.Estado
        });
        await db.SaveChangesAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
        return new(codigo, solicitud.ExpedienteId, solicitud.Expediente.Estado);
    }

    private void Finalizar(SolicitudCiudadana solicitud, EstadoExpediente estado)
    {
        solicitud.Expediente.Estado = estado;
        if (solicitud.Cupo is not null)
            db.CuposSolicitudes.Remove(solicitud.Cupo);
    }

    private Task AuditarHechoAsync(HechoVerificadoSolicitud hecho, ResultadoAuditoria resultado, string codigo, Guid? expediente = null) =>
        audit.SaveAsync([new AuditoriaLog
        {
            CorrelationId = hecho.Correlacion == Guid.Empty ? Guid.NewGuid() : hecho.Correlacion,
            ExpedienteId = expediente,
            ActorId = hecho.Tipo == TipoHechoSolicitud.Publicacion ? "M05" : "M04",
            Operacion = "M03.HechoSolicitud", Recurso = "M03", Resultado = resultado, CodigoError = codigo,
            FechaUtc = clock.GetUtcNow()
        }]);

    internal async Task<IDbContextTransaction?> LockAsync(string solicitante, CancellationToken ct)
    {
        if (!db.Database.IsRelational())
            return null;

        var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        try
        {
            await BloquearSolicitanteAsync(solicitante, ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    internal Task BloquearSolicitanteAsync(string solicitante, CancellationToken ct)
    {
        var resource = "M03:Solicitante:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(solicitante.ToUpperInvariant())));
        return AdquirirBloqueoAsync(resource, ct);
    }

    internal Task BloquearActaAsync(Guid acta, CancellationToken ct) =>
        db.Database.IsRelational() ? AdquirirBloqueoAsync($"M01:Acta:{acta:N}", ct) : Task.CompletedTask;

    internal Task<bool> ActaSuspendidaAsync(Guid acta, CancellationToken ct) =>
        db.ActasRegistrales.AnyAsync(x => x.ActaRegistralId == acta && x.Suspendida, ct);

    private Task AdquirirBloqueoAsync(string recurso, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @resultado int;
            EXEC @resultado = sys.sp_getapplock @Resource = {recurso}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @resultado < 0 THROW 51065, 'No se obtuvo el bloqueo de solicitud.', 1;
            """, ct);
}
