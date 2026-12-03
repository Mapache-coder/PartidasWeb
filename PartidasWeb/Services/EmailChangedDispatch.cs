namespace PartidasWeb.Services;

internal sealed class EmailChangedDispatch(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<EmailChangedDispatch> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30), clock);
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<CitizenAccountChanges>().NotifyPreviousAsync(ct);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("No se pudo completar el aviso de cambio de correo.");
            }
        }
    }
}
