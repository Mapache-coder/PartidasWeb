using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class ImposibilidadEmision(AuditoriaDbContext db, SolicitudesCiudadanas solicitudes,
    AtencionPagadaService atencion, DevolucionesSat devoluciones, DestinatariosHitos personal, AvisosOperativos avisos, TimeProvider clock)
{
    public async Task<List<EvaluacionImposibilidadEmision>> PendientesAsync(string actor, CancellationToken ct) =>
        await PuedeResolverAsync(actor, ct)
            ? await Pendientes()
                .OrderBy(x => x.PropuestaUtc).ThenBy(x => x.Id).ToListAsync(ct) : [];

    internal async Task<List<Guid>> TareasPendientesAsync(string actor, CancellationToken ct) =>
        await PuedeResolverAsync(actor, ct) ? await Pendientes().Select(x => x.Id).ToListAsync(ct) : [];

    private IQueryable<EvaluacionImposibilidadEmision> Pendientes() =>
        db.EvaluacionesImposibilidadEmision.AsNoTracking().Where(x => x.Estado == EstadoImposibilidadEmision.Pendiente);

    public async Task<OriginalResult> ProponerAsync(string actor, Guid expediente, Guid revision, MotivoDevolucionSat? motivo,
        string? evidencia, Guid correlacion, CancellationToken ct)
    {
        evidencia = evidencia?.Trim();
        if (motivo is not { } razon || !Enum.IsDefined(razon) || razon.EsExcepcional() ||
            evidencia is not { Length: > 0 and <= 1000 } || correlacion == Guid.Empty)
            return OriginalResult.Invalid;

        await using var tx = await solicitudes.LockAsync(AtencionPagadaService.DispatchLock, ct);
        if (tx is null || !await personal.Personal(PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente).AnyAsync(x => x == actor, ct))
            return OriginalResult.Missing;
        var tarea = await CargarAtencionAsync(expediente, ct);
        if (tarea is null || tarea.TrabajadorId != actor)
            return OriginalResult.Missing;
        if (tarea.Revision != revision || !PuedeEvaluarse(tarea.Solicitud))
            return OriginalResult.Conflict;

        var previo = await db.EvaluacionesImposibilidadEmision.SingleOrDefaultAsync(x => x.ExpedienteId == expediente &&
            x.Estado != EstadoImposibilidadEmision.Denegada, ct);
        if (previo is not null)
            return previo.Estado == EstadoImposibilidadEmision.Pendiente && previo.RevisionAtencion == revision &&
                previo.ProponenteId == actor && previo.Motivo == razon && previo.Evidencia == evidencia
                ? OriginalResult.Success : OriginalResult.Conflict;
        var propuesta = new EvaluacionImposibilidadEmision { ExpedienteId = expediente, RevisionAtencion = revision,
            ProponenteId = actor, Motivo = razon, Evidencia = evidencia, PropuestaUtc = clock.GetUtcNow() };
        db.EvaluacionesImposibilidadEmision.Add(propuesta);
        Auditar(expediente, actor, correlacion, "IMPOSIBILIDAD_PROPUESTA", ResultadoAuditoria.Pendiente);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return OriginalResult.Success;
    }

    public async Task<OriginalResult> ResolverAsync(string actor, Guid id, bool confirmar, string? justificacion,
        Guid correlacion, CancellationToken ct)
    {
        justificacion = justificacion?.Trim();
        if (justificacion is not { Length: > 0 and <= 500 } || correlacion == Guid.Empty)
            return OriginalResult.Invalid;
        await using var tx = await solicitudes.LockAsync(AtencionPagadaService.DispatchLock, ct);
        if (tx is null || !await PuedeResolverAsync(actor, ct))
            return OriginalResult.Missing;
        var propuesta = await db.EvaluacionesImposibilidadEmision.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (propuesta is null || string.Equals(propuesta.ProponenteId, actor, StringComparison.OrdinalIgnoreCase))
            return OriginalResult.Missing;
        var decision = confirmar ? EstadoImposibilidadEmision.Confirmada : EstadoImposibilidadEmision.Denegada;
        if (propuesta.Estado != EstadoImposibilidadEmision.Pendiente)
            return propuesta.Estado == decision && propuesta.EvaluadorId == actor && propuesta.JustificacionDecision == justificacion
                ? OriginalResult.Success : OriginalResult.Conflict;

        if (confirmar)
        {
            var owner = await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == propuesta.ExpedienteId)
                .Select(x => x.SolicitanteId).SingleAsync(ct);
            await solicitudes.BloquearSolicitanteAsync(owner, ct);
            var tarea = await CargarAtencionAsync(propuesta.ExpedienteId, ct);
            if (tarea is null || tarea.Revision != propuesta.RevisionAtencion || !PuedeEvaluarse(tarea.Solicitud) ||
                !await atencion.ResolverIntentosSinPublicacionAsync(propuesta.ExpedienteId, actor, correlacion,
                    "FIRMA_INVALIDADA_IMPOSIBILIDAD", ct))
                return OriginalResult.Conflict;
            var solicitud = tarea.Solicitud;
            solicitud.Expediente.Estado = EstadoExpediente.NoEmitible;
            solicitud.Expediente.FechaActualizacionUtc = clock.GetUtcNow();
            solicitud.Revision = Guid.NewGuid();
            tarea.Revision = Guid.NewGuid();
            await devoluciones.VincularImposibilidadAsync(propuesta, solicitud, actor, correlacion, ct);
            avisos.Registrar(propuesta.ExpedienteId, propuesta.Id, TipoAviso(propuesta.Motivo), owner, correlacion);
        }
        propuesta.Estado = decision;
        propuesta.EvaluadorId = actor;
        propuesta.JustificacionDecision = justificacion;
        propuesta.DecisionUtc = clock.GetUtcNow();
        Auditar(propuesta.ExpedienteId, actor, correlacion, confirmar ? "IMPOSIBILIDAD_CONFIRMADA" : "IMPOSIBILIDAD_DENEGADA",
            confirmar ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return OriginalResult.Success;
    }

    private Task<bool> PuedeResolverAsync(string actor, CancellationToken ct) =>
        personal.Personal(PortalPolicies.Administrador, PortalPolicies.ResolverImposibilidadEmision).AnyAsync(x => x == actor, ct);

    private Task<AtencionPagada?> CargarAtencionAsync(Guid id, CancellationToken ct) =>
        db.AtencionesPagadas.Include(x => x.Solicitud).ThenInclude(x => x.Expediente).Include(x => x.Solicitud.Cupo)
            .SingleOrDefaultAsync(x => x.ExpedienteId == id, ct);

    private static bool PuedeEvaluarse(SolicitudCiudadana solicitud) =>
        solicitud.Cupo is not null && solicitud.PagoConfirmadoUtc is not null && !solicitud.PagoIncierto &&
        !solicitud.ConciliacionExcepcional && solicitud.Expediente.Estado is
            EstadoExpediente.EnRevision or EstadoExpediente.Subsanacion or EstadoExpediente.Preparacion;

    private static TipoAvisoTramite TipoAviso(MotivoDevolucionSat motivo) => motivo switch
    {
        MotivoDevolucionSat.DocumentoFisicoIrrecuperable => TipoAvisoTramite.EmisionFisicoIrrecuperable,
        MotivoDevolucionSat.DocumentoIlegibleNoSubsanable => TipoAvisoTramite.EmisionIlegible,
        MotivoDevolucionSat.InconsistenciaRegistralNoSubsanable => TipoAvisoTramite.EmisionInconsistente,
        _ => TipoAvisoTramite.EmisionImposible
    };

    private void Auditar(Guid id, string actor, Guid correlacion, string operacion, ResultadoAuditoria resultado) =>
        db.AuditoriaLogs.Add(new() { ExpedienteId = id, ActorId = PortalAuditMiddleware.PseudonimoActor(actor),
            Recurso = "M03", Operacion = operacion, CorrelationId = correlacion, Resultado = resultado, FechaUtc = clock.GetUtcNow() });
}
