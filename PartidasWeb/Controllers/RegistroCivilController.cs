using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
public sealed class RegistroCivilController(MvcWorkflowServices workflows, PortalAccount account,
    IAuthorizationService authorization, RegistryOriginals originals) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Buscar()
    {
        ViewData["ConsultaPublica"] = true;
        return View(new ActaSearchViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RegistryCatalogRegistration.PublicQuery)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Buscar(ActaSearchViewModel model, CancellationToken cancellationToken)
    {
        ViewData["ConsultaPublica"] = true;
        model.Exists = null;
        if (ModelState.IsValid)
        {
            model.Exists = await workflows.FindActaAsync(model, cancellationToken);
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSULTA_INDICE");
        }
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public IActionResult Solicitar() => SolicitudNoDisponible();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    public IActionResult Solicitar(CreateExpedienteViewModel model) => SolicitudNoDisponible();

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Seguimiento(Guid? id, CancellationToken cancellationToken)
    {
        var owner = await account.GetLegacyCitizenKeyAsync();
        if (owner is null || !ModelState.IsValid)
            return NotFound();

        var results = await workflows.GetCitizenExpedientesAsync(owner, id, cancellationToken);
        return id.HasValue && results.Count == 0 ? NotFound() : View(results);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Subsanacion(Guid id, CancellationToken cancellationToken) =>
        await CanSubsanarAsync(id, cancellationToken)
            ? View(new SubsanacionViewModel { ExpedienteId = id })
            : NotFound();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subsanacion(SubsanacionViewModel model, CancellationToken cancellationToken)
    {
        if (!await CanSubsanarAsync(model.ExpedienteId, cancellationToken))
            return NotFound();
        if (!ModelState.IsValid)
            return View(model);

        return StatusCode(StatusCodes.Status503ServiceUnavailable, "El registro de subsanación todavía no está disponible.");
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public IActionResult Alertas() => View();

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public IActionResult Descargar(Guid id) => NotFound();

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    public async Task<IActionResult> Index(TipoActa? tipo, EstadoExpediente? estado, CancellationToken cancellationToken) =>
        View(new ActaListViewModel
        {
            TipoActa = tipo,
            Estado = estado,
            CanEdit = (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded,
            Items = await workflows.GetActasAsync(tipo, estado, cancellationToken)
        });

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    public IActionResult Create() => View(new ActaEditViewModel { Anio = (short)DateTime.UtcNow.Year });

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ActaEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var coincidence = await workflows.HasPotentialMatchAsync(model, cancellationToken);
            var acta = await workflows.CreateActaAsync(model, cancellationToken);
            SetCoincidenceWarning(coincidence);
            return RedirectToAction(nameof(Details), new { id = acta.ActaRegistralId });
        }
        catch (ActaDuplicadaException)
        {
            return DuplicateActa(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var acta = await workflows.GetActaDetailsAsync(id, true, cancellationToken);
        return acta is null ? NotFound() : View(acta);
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ActaEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var expectedVersion = new byte[8];
        var coincidence = false;
        try
        {
            if (model.RowVersion is null ||
                !Convert.TryFromBase64String(model.RowVersion, expectedVersion, out var written) ||
                written != expectedVersion.Length)
                return StaleActa(model);

            coincidence = await workflows.HasPotentialMatchAsync(model, cancellationToken);
            if (!await workflows.UpdateActaAsync(model, expectedVersion, cancellationToken))
            {
                return StaleActa(model);
            }
        }
        catch (ActaDuplicadaException)
        {
            return DuplicateActa(model);
        }

        SetCoincidenceWarning(coincidence);
        return RedirectToAction(nameof(Details), new { id = model.ActaRegistralId });
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var canEdit = (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded;
        var acta = await workflows.GetActaDetailsAsync(id, canEdit, cancellationToken);
        return acta is null ? NotFound() : View(acta);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Originales(Guid id, CancellationToken cancellationToken)
    {
        if (!await originals.ExistsAsync(id, cancellationToken))
            return NotFound();
        return View(new RegistryOriginalsViewModel(id,
            (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded,
            (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoAptitud)).Succeeded,
            await originals.ListAsync(id, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(PrivateRegistryFiles.UploadLimit + 65536)]
    public async Task<IActionResult> CargarOriginal(Guid id, IFormFile? archivo, string? origen, CancellationToken cancellationToken)
    {
        if (archivo is null || archivo.Length is <= 0 or > PrivateRegistryFiles.UploadLimit ||
            string.IsNullOrWhiteSpace(origen) || origen.Length > 100)
            return OriginalResponse(id, OriginalResult.Invalid);
        await using var stream = archivo.OpenReadStream();
        return OriginalResponse(id, await originals.UploadAsync(id, stream, origen,
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken));
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> LeerOriginal(Guid id, Guid originalId, CancellationToken cancellationToken)
    {
        var original = await originals.DownloadAsync(id, originalId, cancellationToken);
        if (original.Content is null)
            return OriginalResponse(id, original.Result);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(original.Content, "application/octet-stream", "original-registral.pdf");
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoAptitud)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EvaluarOriginal(Guid id, Guid originalId, Guid revision, OriginalDecision? decision,
        string? motivo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || decision is null || motivo?.Length > 500)
            return OriginalResponse(id, OriginalResult.Invalid);
        return OriginalResponse(id, await originals.ReviewAsync(id, originalId, revision, decision.Value, motivo,
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken));
    }

    private IActionResult OriginalResponse(Guid acta, OriginalResult result)
    {
        if (result == OriginalResult.Success)
            return RedirectToAction(nameof(Originales), new { id = acta });
        PortalAuditMiddleware.SetOutcome(HttpContext,
            result == OriginalResult.Unavailable ? ResultadoAuditoria.Error : ResultadoAuditoria.Rechazo,
            result == OriginalResult.Conflict ? "ORIGINAL_CONFLICTO" : "ORIGINAL_NO_DISPONIBLE");
        return result switch
        {
            OriginalResult.Missing => NotFound(),
            OriginalResult.Invalid => BadRequest("Revisa el archivo o los datos de la operación."),
            OriginalResult.Conflict => Conflict("La versión cambió. Abre el catálogo nuevamente."),
            _ => StatusCode(StatusCodes.Status503ServiceUnavailable)
        };
    }

    private IActionResult StaleActa(ActaEditViewModel model)
    {
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CONFLICTO_CONCURRENCIA");
        Response.StatusCode = StatusCodes.Status409Conflict;
        ModelState.AddModelError(string.Empty, "No fue posible actualizar el acta. Vuelve a abrirla antes de intentar otro cambio.");
        return View(nameof(Edit), model);
    }

    private void SetCoincidenceWarning(bool coincidence)
    {
        if (coincidence)
            TempData["CoincidenciaRegistral"] = "Hay una coincidencia de titulares o DNI con otra clave. Revisa los datos registrados.";
    }

    private async Task<bool> CanSubsanarAsync(Guid id, CancellationToken cancellationToken) =>
        await account.GetLegacyCitizenKeyAsync() is { } owner &&
        await workflows.CanSubsanarAsync(id, owner, cancellationToken);

    private IActionResult DuplicateActa(ActaEditViewModel model)
    {
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "ACTA_DUPLICADA");
        Response.StatusCode = StatusCodes.Status409Conflict;
        ModelState.AddModelError(string.Empty, "Ya existe un acta con el mismo tipo, número y año. Revisa esos datos antes de guardar.");
        return View(model);
    }

    private IActionResult SolicitudNoDisponible()
    {
        Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return View(nameof(Solicitar));
    }
}
