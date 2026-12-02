using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
public sealed class RegistroCivilController(MvcWorkflowServices workflows, PortalAccount account, IAuthorizationService authorization) : Controller
{
    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public IActionResult Buscar() => View(new ActaSearchViewModel());

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Buscar(ActaSearchViewModel model, CancellationToken cancellationToken)
    {
        model.Results = [];
        if (ModelState.IsValid)
        {
            var result = await workflows.FindActaAsync(model, cancellationToken);
            model.Results = result is null ? [] : [result];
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
            var acta = await workflows.CreateActaAsync(model, cancellationToken);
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
        try
        {
            if (model.RowVersion is null ||
                !Convert.TryFromBase64String(model.RowVersion, expectedVersion, out var written) ||
                written != expectedVersion.Length ||
                !await workflows.UpdateActaAsync(model, expectedVersion, cancellationToken))
            {
                PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CONFLICTO_CONCURRENCIA");
                Response.StatusCode = StatusCodes.Status409Conflict;
                ModelState.AddModelError(string.Empty, "No fue posible actualizar el acta. Vuelve a abrirla antes de intentar otro cambio.");
                return View(model);
            }
        }
        catch (ActaDuplicadaException)
        {
            return DuplicateActa(model);
        }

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
