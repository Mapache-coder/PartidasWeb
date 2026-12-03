using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize(Policy = PortalPolicies.FirmarEmisionSimulada)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CertificacionController(CertificacionSimulada service, PortalAccount account) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Bandeja(CancellationToken ct) =>
        await account.GetUserAsync() is { } user ? View(await service.BandejaAsync(user.Id, ct)) : NotFound();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Actualizar(CancellationToken ct)
    {
        await service.AsignarPendientesAsync(PortalAuditMiddleware.GetCorrelation(HttpContext), ct);
        return RedirectToAction(nameof(Bandeja));
    }

    [HttpGet]
    public async Task<IActionResult> Original(Guid expedienteId, Guid revisionPreparacion, Guid revisionOriginal, CancellationToken ct)
    {
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        var stream = await service.PrevisualizarAsync(user.Id, new(expedienteId, revisionPreparacion, revisionOriginal, Guid.Empty),
            PortalAuditMiddleware.GetCorrelation(HttpContext), ct);
        if (stream is null)
            return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, expedienteId);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "VISTA_PREVIA_PRIVADA");
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "frame-ancestors 'same-origin'";
        Response.Headers.ContentDisposition = "inline; filename=preparacion-registral.pdf";
        return File(stream, "application/pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Firmar(ComandoFirma comando, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        var resultado = await service.FirmarAsync(user.Id, comando, PortalAuditMiddleware.GetCorrelation(HttpContext), ct);
        if (resultado.Exito)
        {
            PortalAuditMiddleware.SetExpediente(HttpContext, comando.ExpedienteId);
            TempData["CertificacionLista"] = "La emisión simulada quedó publicada.";
            return RedirectToAction(nameof(Bandeja));
        }
        var indisponible = resultado.Codigo is "ARCHIVO_NO_DISPONIBLE" or "ALMACEN_NO_DISPONIBLE" or "URL_PUBLICA_NO_CONFIGURADA";
        PortalAuditMiddleware.SetOutcome(HttpContext, indisponible ? ResultadoAuditoria.Error : ResultadoAuditoria.Rechazo, resultado.Codigo);
        if (indisponible)
            return StatusCode(503, "La emisión sigue pendiente. Puedes reintentar cuando el servicio esté disponible.");
        return resultado.Codigo switch
        {
            "RECURSO_NO_DISPONIBLE" => NotFound(),
            "DATOS_INVALIDOS" => BadRequest(),
            _ => Conflict("La preparación o sus permisos cambiaron. Vuelve a cargar la bandeja.")
        };
    }
}
