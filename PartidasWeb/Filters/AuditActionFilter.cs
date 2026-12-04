using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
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
        {
            PortalAuditMiddleware.SetOutcome(context, ResultadoAuditoria.Rechazo, "ACCESO_DENEGADO");
            if (context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is
                { ControllerName: "RegistroCivil" } action &&
                (action.ActionName == "BuscarAutenticada" ||
                 action.ActionName == "Solicitar" && HttpMethods.IsGet(context.Request.Method)))
                return RedirigirBusquedaAsync(context, policy, authorizationResult.Challenged);
        }
        return defaultHandler.HandleAsync(next, context, policy, authorizationResult);
    }

    private static async Task RedirigirBusquedaAsync(HttpContext context, AuthorizationPolicy policy, bool challenge)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = $"{context.Request.PathBase}/RegistroCivil/BuscarAutenticada"
        };
        Task RedirigirAsync(string? scheme) => challenge
            ? context.ChallengeAsync(scheme, properties)
            : context.ForbidAsync(scheme, properties);

        if (policy.AuthenticationSchemes.Count == 0)
        {
            await RedirigirAsync(null);
            return;
        }
        foreach (var scheme in policy.AuthenticationSchemes)
            await RedirigirAsync(scheme);
    }
}

public sealed class PortalAuditMiddleware(RequestDelegate next, PortalAuditWriter writer)
{
    private static readonly object OutcomeKey = new();
    private static readonly object AuditedKey = new();
    private static readonly object CorrelationKey = new();
    private static readonly object MailKey = new();
    private static readonly object ExpedienteKey = new();
    private static readonly object ActaKey = new();
    private static readonly object CambioCatalogoKey = new();

    public static void SetOutcome(HttpContext http, ResultadoAuditoria result, string code) =>
        http.Items.TryAdd(OutcomeKey, (result, code));

    public static Guid GetCorrelation(HttpContext http) =>
        http.Items.TryGetValue(CorrelationKey, out var value) && value is Guid id ? id : Guid.Empty;

    internal static void SetExpediente(HttpContext http, Guid id) => http.Items[ExpedienteKey] = id;
    internal static void SetActa(HttpContext http, Guid id) => http.Items[ActaKey] = id;
    internal static void CatalogoAuditado(HttpContext http) => http.Items[CambioCatalogoKey] = true;

    public static void SetMailOutcome(HttpContext http, ResultadoAuditoria result, string code) =>
        http.Items.TryAdd(MailKey, (result, code));

    public static void SetMailOutcome(HttpContext http, Services.IdentityFlowResult result)
    {
        if (PortalAuditWriter.MailOutcome(result) is { } mail)
            SetMailOutcome(http, mail.Result, mail.Code);
    }

    public async Task InvokeAsync(HttpContext http)
    {
        var action = http.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        var auditedAction = action?.ControllerName is "Cuenta" or "RegistroCivil" or "MesaPartes" or "PagosSat" or "Atencion" or "Certificacion" or "Devoluciones" or "Notificaciones" or "Personal" or "Administracion";
        var sessionRejected = http.Items.TryGetValue(OutcomeKey, out var decision) &&
            decision is ValueTuple<ResultadoAuditoria, string> { Item2: "SESION_CIUDADANA_INACTIVA" or "SESION_CIUDADANA_REVOCADA"
                or "SESION_MUNICIPAL_INACTIVA" or "SESION_MUNICIPAL_REVOCADA" };
        if ((!auditedAction && !sessionRejected) ||
            !http.Items.TryAdd(AuditedKey, true))
        {
            await next(http);
            return;
        }

        var correlation = Guid.NewGuid();
        http.Items[CorrelationKey] = correlation;
        var operation = auditedAction ? $"{action!.ControllerName}.{action.ActionName}" :
            decision is ValueTuple<ResultadoAuditoria, string> { Item2: "SESION_MUNICIPAL_INACTIVA" or "SESION_MUNICIPAL_REVOCADA" }
                ? "Cuenta.SesionMunicipal" : "Cuenta.SesionCiudadana";
        var resource = auditedAction ? action!.ControllerName : "Cuenta";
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
            var actor = GetAuditActor(http.User);
            var entries = new List<AuditoriaLog>
            {
                new()
                {
                    CorrelationId = correlation,
                    ExpedienteId = result == ResultadoAuditoria.Exito && http.Items[ExpedienteKey] is Guid id ? id : null,
                    ActorId = actor,
                    Operacion = operation,
                    Recurso = result == ResultadoAuditoria.Exito && http.Items[ActaKey] is Guid acta ? $"ActaRegistral:{acta:N}" : resource,
                    Resultado = result,
                    CodigoError = code,
                    FechaUtc = DateTimeOffset.UtcNow
                }
            };
            if (http.Items.TryGetValue(MailKey, out var mailValue) &&
                mailValue is ValueTuple<ResultadoAuditoria, string> mail)
                entries.Add(PortalAuditWriter.MailEntry(correlation, action!.ActionName, mail, actor));
            if (result != ResultadoAuditoria.Exito || !http.Items.ContainsKey(CambioCatalogoKey))
                await writer.SaveAsync(entries);
        }
    }

    private static (ResultadoAuditoria Result, string? Code) GetOutcome(HttpContext http, bool failed)
    {
        if (failed)
            return (ResultadoAuditoria.Error, "ERROR_MVC");
        if (http.Items.TryGetValue(OutcomeKey, out var value) && value is ValueTuple<ResultadoAuditoria, string> outcome
            && (http.Response.StatusCode < 500 || outcome.Item1 == ResultadoAuditoria.Error))
            return outcome;
        if (http.Response.StatusCode >= 500)
            return (ResultadoAuditoria.Error, "ERROR_MVC");
        return http.Response.StatusCode switch
        {
            401 or 403 or 404 => (ResultadoAuditoria.Rechazo, "RECURSO_NO_DISPONIBLE"),
            409 => (ResultadoAuditoria.Rechazo, "CONFLICTO_CONCURRENCIA"),
            >= 400 => (ResultadoAuditoria.Rechazo, "SOLICITUD_RECHAZADA"),
            _ => (ResultadoAuditoria.Exito, null)
        };
    }

    private static string? GetAuditActor(ClaimsPrincipal principal) =>
        PseudonimoActor(principal.Identity?.IsAuthenticated == true ? principal.FindFirstValue(ClaimTypes.NameIdentifier) : null);

    internal static string? PseudonimoActor(string? id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("PartidasWeb/Auditoria/" + id));
        return Convert.ToBase64String(hash, 0, 15).Replace('+', '-').Replace('/', '_');
    }
}

public sealed class PortalAuditWriter(IServiceScopeFactory scopes, ILogger<PortalAuditWriter> logger)
{
    internal static (ResultadoAuditoria Result, string Code)? MailOutcome(Services.IdentityFlowResult result) =>
        result switch
        {
            Services.IdentityFlowResult.Dispatched => (ResultadoAuditoria.Exito, "SMTP_ACEPTADO"),
            Services.IdentityFlowResult.DeliveryFailed => (ResultadoAuditoria.Error, "SMTP_RECHAZADO"),
            Services.IdentityFlowResult.DeliveryUncertain => (ResultadoAuditoria.Pendiente, "SMTP_ENTREGA_INCIERTA"),
            _ => null
        };

    internal static AuditoriaLog MailEntry(Guid correlation, string action, (ResultadoAuditoria Result, string Code) outcome,
        string? actor = null) => new()
    {
        CorrelationId = correlation,
        ActorId = actor,
        Operacion = $"M06.{action}",
        Recurso = "M06",
        Resultado = outcome.Result,
        CodigoError = outcome.Code,
        FechaUtc = DateTimeOffset.UtcNow
    };

    internal async Task SaveAsync(IReadOnlyList<AuditoriaLog> entries)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            db.AuditoriaLogs.AddRange(entries);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await db.SaveChangesAsync(timeout.Token);
        }
        catch (Exception)
        {
            logger.LogError("Fallo de auditoría de {Operacion}. Correlación {CorrelationId}",
                entries[0].Operacion, entries[0].CorrelationId);
        }
    }
}
