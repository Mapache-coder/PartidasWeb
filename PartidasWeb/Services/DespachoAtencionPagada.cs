namespace PartidasWeb.Services;

internal sealed class DespachoAtencionPagada(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<DespachoAtencionPagada> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60), clock);
        while (await timer.WaitForNextTickAsync(ct))
            await IntentarAsync(scopes, logger, Guid.NewGuid(), ct);
    }

    internal static async Task IntentarAsync(IServiceScopeFactory scopes, ILogger logger, Guid correlation, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            if (scope.ServiceProvider.GetService<AtencionPagadaService>() is { } atencion)
                await atencion.DespacharAsync(correlation, ct);
            if (scope.ServiceProvider.GetService<CertificacionSimulada>() is { } certificacion)
                await certificacion.AsignarPendientesAsync(correlation, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The committed payment remains eligible for the next sweep.
        }
        catch (Exception)
        {
            logger.LogWarning("No se completó el despacho de atención pagada. Correlación {CorrelationId}", correlation);
        }
    }
}
