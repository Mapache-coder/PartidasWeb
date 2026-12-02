using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Filters;

public sealed class AuditActionFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ForbidResult or ChallengeResult)
            PortalAuditMiddleware.SetOutcome(context.HttpContext, ResultadoAuditoria.Rechazo, "ACCESO_DENEGADO");
        else if (!context.ModelState.IsValid)
            PortalAuditMiddleware.SetOutcome(context.HttpContext, ResultadoAuditoria.Rechazo, "VALIDACION_RECHAZADA");
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}

public sealed class PortalAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler defaultHandler = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizationResult)
    {
        if (authorizationResult.Forbidden || authorizationResult.Challenged)
            PortalAuditMiddleware.SetOutcome(context, ResultadoAuditoria.Rechazo, "ACCESO_DENEGADO");
        return defaultHandler.HandleAsync(next, context, policy, authorizationResult);
    }
}

public sealed class PortalAuditMiddleware(RequestDelegate next, IServiceScopeFactory scopes, ILogger<PortalAuditMiddleware> logger)
{
    private static readonly object OutcomeKey = new();
    private static readonly object AuditedKey = new();

    public static void SetOutcome(HttpContext http, ResultadoAuditoria result, string code) =>
        http.Items.TryAdd(OutcomeKey, (result, code));

    public async Task InvokeAsync(HttpContext http)
    {
        var action = http.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (action is null || action.ControllerName is not ("Cuenta" or "RegistroCivil" or "MesaPartes") ||
            !http.Items.TryAdd(AuditedKey, true))
        {
            await next(http);
            return;
        }

        var correlation = Guid.NewGuid();
        var operation = $"{action.ControllerName}.{action.ActionName}";
        var failed = false;
        try
        {
            await next(http);
        }
        catch
        {
            failed = true;
            throw;
        }
        finally
        {
            var (result, code) = GetOutcome(http, failed);
            try
            {
                // Save independently of changes tracked by a rejected or failed business operation.
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
                db.AuditoriaLogs.Add(new AuditoriaLog
                {
                    CorrelationId = correlation,
                    ActorId = GetAuditActor(http.User),
                    Operacion = operation,
                    Recurso = action.ControllerName,
                    Resultado = result,
                    CodigoError = code,
                    FechaUtc = DateTimeOffset.UtcNow
                });
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await db.SaveChangesAsync(timeout.Token);
            }
            catch (Exception)
            {
                logger.LogError("Fallo de auditoría de {Operacion}. Correlación {CorrelationId}", operation, correlation);
            }
        }
    }

    private static (ResultadoAuditoria Result, string? Code) GetOutcome(HttpContext http, bool failed)
    {
        if (failed || http.Response.StatusCode >= 500)
            return (ResultadoAuditoria.Error, "ERROR_MVC");
        if (http.Items.TryGetValue(OutcomeKey, out var value) && value is ValueTuple<ResultadoAuditoria, string> outcome)
            return outcome;
        return http.Response.StatusCode switch
        {
            401 or 403 or 404 => (ResultadoAuditoria.Rechazo, "RECURSO_NO_DISPONIBLE"),
            409 => (ResultadoAuditoria.Rechazo, "CONFLICTO_CONCURRENCIA"),
            >= 400 => (ResultadoAuditoria.Rechazo, "SOLICITUD_RECHAZADA"),
            _ => (ResultadoAuditoria.Exito, null)
        };
    }

    private static string? GetAuditActor(ClaimsPrincipal principal)
    {
        var id = principal.Identity?.IsAuthenticated == true ? principal.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        if (string.IsNullOrEmpty(id))
            return null;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("PartidasWeb/Auditoria/" + id));
        return Convert.ToBase64String(hash, 0, 15).Replace('+', '-').Replace('/', '_');
    }
}
