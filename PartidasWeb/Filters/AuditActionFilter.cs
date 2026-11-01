using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Filters;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Filters;

public sealed class AuditActionFilter(AuditoriaDbContext db, ILogger<AuditActionFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        var user = context.HttpContext.User;
        var actor = user.Identity?.IsAuthenticated == true
            ? user.FindFirst("Dni")?.Value ?? user.Identity.Name
            : null;

        try
        {
            db.AuditoriaLogs.Add(new AuditoriaLog
            {
                CorrelationId = Guid.TryParse(context.HttpContext.TraceIdentifier, out var correlationId) ? correlationId : Guid.NewGuid(),
                ActorId = actor,
                Operacion = $"{context.RouteData.Values["controller"]}.{context.RouteData.Values["action"]}",
                Recurso = context.HttpContext.Request.Path.Value ?? "MVC",
                Resultado = executed.Exception is null ? ResultadoAuditoria.Exito : ResultadoAuditoria.Error,
                CodigoError = executed.Exception is null ? null : "ERROR_MVC",
                FechaUtc = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "No se pudo registrar la auditoría de la acción MVC {Path}", context.HttpContext.Request.Path);
        }
    }
}
