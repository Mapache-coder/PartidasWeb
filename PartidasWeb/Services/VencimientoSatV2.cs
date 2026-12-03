using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

internal sealed class VencimientoSatV2(IServiceScopeFactory scopes, TimeProvider clock, PortalAuditWriter audit,
    ILogger<VencimientoSatV2> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await RevisarAsync(ct);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("La revisión de vencimiento de órdenes SAT simuladas no pudo completarse.");
            }
        }
    }

    private async Task RevisarAsync(CancellationToken ct)
    {
        await using var read = scopes.CreateAsyncScope();
        var db = read.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var now = clock.GetUtcNow();
        var recuperables = await db.OrdenesSatV2.AsNoTracking()
            .Where(x => x.Solicitud.PagoVirtual && x.Estado == EstadoOrdenSatV2.Incierta &&
                (x.Cobro != null || x.AusenciaAcreditada))
            .OrderBy(x => x.EmitidaUtc).ThenBy(x => x.Id).Select(x => new { x.Id, x.ExpedienteId }).Take(50).ToListAsync(ct);
        foreach (var pendiente in recuperables)
        {
            await using var attempt = scopes.CreateAsyncScope();
            var correlation = Guid.NewGuid();
            var service = attempt.ServiceProvider.GetRequiredService<PagosSatV2>();
            var result = await service.RecuperarVirtualAsync(pendiente.Id, correlation, ct);
            if (!result.Exito)
                await AuditarAsync(correlation, pendiente.ExpedienteId, false, result.Codigo);
        }
        var ordenes = await db.OrdenesSatV2.AsNoTracking()
            .Where(x => x.Estado == EstadoOrdenSatV2.Pendiente && (x.VenceUtc <= now ||
                db.ActasRegistrales.Any(a => a.ActaRegistralId == x.Solicitud.ActaRegistralId && a.Suspendida)) && !x.Solicitud.PagoIncierto &&
                !x.Solicitud.ConciliacionExcepcional && x.Solicitud.OrdenId == x.Id && x.Solicitud.Cupo != null)
            .OrderBy(x => x.VenceUtc).ThenBy(x => x.Id)
            .Select(x => new { x.Referencia, x.ExpedienteId, x.Importe, x.Moneda }).Take(50).ToListAsync(ct);
        foreach (var orden in ordenes)
        {
            await using var attempt = scopes.CreateAsyncScope();
            var correlation = Guid.NewGuid();
            var service = attempt.ServiceProvider.GetRequiredService<PagosSatV2>();
            var result = await service.OperarAsync(new(orden.Referencia, orden.ExpedienteId, orden.Importe, orden.Moneda,
                Guid.NewGuid(), correlation, AccionSatV2.Vencer), ct);
            await AuditarAsync(correlation, orden.ExpedienteId, result.Exito, result.Codigo);
        }

        var sinOrden = await db.SolicitudesCiudadanas.AsNoTracking()
            .Where(x => x.OrdenId == null && x.Cupo != null && !x.PagoIncierto && !x.ConciliacionExcepcional &&
                (x.ReservaHastaUtc <= now || db.ActasRegistrales.Any(a => a.ActaRegistralId == x.ActaRegistralId && a.Suspendida)) &&
                x.Expediente.Estado == EstadoExpediente.PendientePago &&
                !db.PagosSat.Any(p => p.ExpedienteId == x.ExpedienteId) &&
                !db.OrdenesSatV2.Any(o => o.ExpedienteId == x.ExpedienteId && (o.Vigente || o.Cobro != null)))
            .OrderBy(x => x.ReservaHastaUtc).ThenBy(x => x.ExpedienteId)
            .Select(x => x.ExpedienteId).Take(50).ToListAsync(ct);
        foreach (var id in sinOrden)
        {
            await using var attempt = scopes.CreateAsyncScope();
            var correlation = Guid.NewGuid();
            var service = attempt.ServiceProvider.GetRequiredService<PagosSatV2>();
            var closed = await service.CerrarSinOrdenAsync(id, correlation, ct);
            await AuditarAsync(correlation, id, closed, closed ? "CIERRE_SIN_ORDEN" : "CIERRE_NO_APLICABLE");
        }
    }

    private Task AuditarAsync(Guid correlation, Guid id, bool success, string code) =>
        audit.SaveAsync([new AuditoriaLog
        {
            CorrelationId = correlation, ExpedienteId = success ? id : null, ActorId = "M04",
            Operacion = "PagosSat.Vencimiento", Recurso = "M04", FechaUtc = clock.GetUtcNow(),
            Resultado = success ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo, CodigoError = code
        }]);
}
