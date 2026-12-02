using System.Threading.Channels;
using Microsoft.AspNetCore.Identity;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class PublicIdentityMailQueue(IServiceScopeFactory scopes, PortalAuditWriter audit, TimeProvider clock)
    : BackgroundService
{
    private sealed record Request(string Email, IdentityChallengePurpose Purpose, string ActionPath,
        Guid Correlation, DateTimeOffset AcceptedAt);

    private readonly Channel<Request> queue = Channel.CreateBounded<Request>(new BoundedChannelOptions(64)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.Wait
    });

    public bool TryEnqueue(string email, IdentityChallengePurpose purpose, string actionPath, Guid correlation) =>
        queue.Writer.TryWrite(new(email, purpose, actionPath, correlation, clock.GetUtcNow()));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in queue.Reader.ReadAllAsync(stoppingToken))
        {
            var action = request.Purpose == IdentityChallengePurpose.ConfirmEmail ? "ResendConfirmation" : "ForgotPassword";
            (ResultadoAuditoria Result, string Code) outcome;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var identity = scope.ServiceProvider.GetRequiredService<CitizenIdentity>();
                var expired = clock.GetUtcNow() - request.AcceptedAt >= TimeSpan.FromMinutes(2);
                var result = IdentityFlowResult.Pending;
                if (!expired && identity.Enabled)
                {
                    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                    var user = await users.FindByEmailAsync(request.Email);
                    result = await identity.SendLinkAsync(user, request.Purpose, request.ActionPath, request.Correlation, stoppingToken);
                }
                outcome = PortalAuditWriter.MailOutcome(result) ??
                    (ResultadoAuditoria.Pendiente, expired ? "ENVIO_EN_COLA_VENCIDO" : "ENVIO_OMITIDO");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                outcome = (ResultadoAuditoria.Error, "ERROR_PROCESO_CORREO");
            }
            await audit.SaveAsync([PortalAuditWriter.MailEntry(request.Correlation, action, outcome)]);
        }
    }
}
