using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AtencionController(AtencionPagadaService service, PortalAccount account) : Controller
{
    [HttpGet]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    public async Task<IActionResult> Bandeja(CancellationToken ct)
    {
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        return View(new BandejaAtencion(await service.DisponibleAsync(user.Id, ct), await service.BandejaAsync(user.Id, ct),
            await service.BandejaAsync(user.Id, ct, preparadas: true)));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Disponibilidad(bool disponible, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user || !await service.CambiarDisponibilidadAsync(user.Id, disponible, ct))
            return NotFound();
        return RedirectToAction(nameof(Bandeja));
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    public async Task<IActionResult> Detalle(Guid id, CancellationToken ct)
    {
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        var (tarea, versiones) = await service.DetalleAsync(user.Id, id, ct);
        if (tarea is null)
            return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, id);
        return View(new DetalleAtencion(tarea, versiones));
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    public async Task<IActionResult> Pdf(Guid id, Guid version, CancellationToken ct)
    {
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        var (result, content) = await service.DescargarAsync(user.Id, id, version, ct);
        if (result != OriginalResult.Success)
            return Resolver(result, id);
        PortalAuditMiddleware.SetExpediente(HttpContext, id);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "VISTA_PREVIA_PRIVADA");
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "frame-ancestors 'same-origin'";
        Response.Headers.ContentDisposition = "inline; filename=original-registral.pdf";
        return File(content!, "application/pdf");
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cargar(Guid id, Guid revision, IFormFile? pdf, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        return Resolver(await service.CargarAsync(user.Id, id, revision, pdf, ct), id);
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revisar(Guid id, Guid revision, RevisionDigital revisionPdf, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        return Resolver(await service.RevisarAsync(user.Id, id, revision, revisionPdf, PortalAuditMiddleware.GetCorrelation(HttpContext), ct),
            id, revisionPdf.Decision == OriginalDecision.VerificarApto ? nameof(Bandeja) : nameof(Detalle));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Preparar(Guid id, Guid revision, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        return Resolver(await service.PrepararExistenteAsync(user.Id, id, revision, PortalAuditMiddleware.GetCorrelation(HttpContext), ct),
            id, nameof(Bandeja));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.AtenderExpediente)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subsanar(Guid id, Guid revision, string? motivo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        return Resolver(await service.SubsanarAsync(user.Id, id, revision, motivo,
            PortalAuditMiddleware.GetCorrelation(HttpContext), ct), id);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.ReasignarExpediente)]
    public async Task<IActionResult> Supervision(CancellationToken ct) =>
        View(new SupervisionAtencion(await service.SupervisarAsync(ct, incluirPreparadas: true), await service.OpcionesReasignacionAsync(ct)));

    [HttpPost]
    [Authorize(Policy = PortalPolicies.ReasignarExpediente)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reasignar(Guid id, Guid revision, string? trabajador, string? motivo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } user)
            return NotFound();
        return Resolver(await service.ReasignarAsync(user.Id, id, revision, trabajador, motivo,
            PortalAuditMiddleware.GetCorrelation(HttpContext), ct), id, nameof(Supervision));
    }

    private IActionResult Resolver(OriginalResult result, Guid id, string siguiente = nameof(Detalle))
    {
        if (result == OriginalResult.Success)
        {
            PortalAuditMiddleware.SetExpediente(HttpContext, id);
            return RedirectToAction(siguiente, new { id });
        }
        PortalAuditMiddleware.SetOutcome(HttpContext,
            result == OriginalResult.Unavailable ? ResultadoAuditoria.Error : ResultadoAuditoria.Rechazo,
            result switch
            {
                OriginalResult.Conflict => "REVISION_NO_VIGENTE",
                OriginalResult.Invalid => "DATOS_O_PDF_INVALIDOS",
                OriginalResult.Unavailable => "ARCHIVO_NO_DISPONIBLE",
                _ => "RECURSO_NO_DISPONIBLE"
            });
        return result switch
        {
            OriginalResult.Conflict => Conflict("El expediente o la versión cambió. Vuelve a cargar la página."),
            OriginalResult.Invalid => BadRequest("Revisa los datos y el documento PDF."),
            OriginalResult.Unavailable => StatusCode(503, "El original íntegro no está disponible."),
            _ => NotFound()
        };
    }
}

public sealed record BandejaAtencion(bool Disponible, IReadOnlyList<AtencionResumen> Tareas, IReadOnlyList<AtencionResumen> Preparadas);
public sealed record DetalleAtencion(AtencionResumen Tarea, IReadOnlyList<OriginalListItem> Versiones);
public sealed record SupervisionAtencion(IReadOnlyList<AtencionResumen> Tareas, IReadOnlyList<IdentidadMunicipal> Trabajadores);
