using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
public sealed class MesaPartesController(MvcWorkflowServices workflows, PortalAccount account, IAssignedExpedientes assignments,
    IAuthorizationService authorization) : Controller
{
    [HttpGet]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    public async Task<IActionResult> Bandeja(InboxFilterViewModel filter, CancellationToken cancellationToken)
    {
        filter.Items = await workflows.GetOperatorInboxAsync(filter, await ActiveAssignmentsAsync(cancellationToken), cancellationToken);
        return View(filter);
    }

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Validar(string? codigo, CancellationToken ct)
    {
        var verificable = HttpContext.RequestServices.GetService<CertificacionSimulada>() is { } service &&
            await service.VerificarPublicaAsync(codigo, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, verificable ? ResultadoAuditoria.Exito : ResultadoAuditoria.Pendiente,
            verificable ? "EMISION_SIMULADA_VERIFICABLE" : "SIN_EMISION_VERIFICABLE");
        return View(verificable);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    public async Task<IActionResult> Revisar(Guid id, CancellationToken cancellationToken) =>
        await CanReviewAsync(id, cancellationToken)
            ? View(new OperatorDecisionViewModel { ExpedienteId = id })
            : NotFound();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revisar(OperatorDecisionViewModel model, CancellationToken cancellationToken)
    {
        if (!await CanReviewAsync(model.ExpedienteId, cancellationToken))
            return NotFound();
        if (!ModelState.IsValid)
            return View(nameof(Revisar), model);

        return StatusCode(StatusCodes.Status503ServiceUnavailable, "El registro de decisiones todavía no está disponible.");
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Validar(OperatorDecisionViewModel model, CancellationToken cancellationToken) =>
        Revisar(model, cancellationToken);

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Observaciones(OperatorObservationViewModel model, CancellationToken cancellationToken)
    {
        if (!await CanReviewAsync(model.ExpedienteId, cancellationToken))
            return NotFound();
        if (!ModelState.IsValid)
            return View(model);

        return StatusCode(StatusCodes.Status503ServiceUnavailable, "El registro de observaciones todavía no está disponible.");
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    public IActionResult Ocr(Guid id) => NotFound();

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    public async Task<IActionResult> Duplicidad(Guid id, CancellationToken cancellationToken) =>
        await CanReviewAsync(id, cancellationToken)
            ? View(new DuplicateReviewViewModel { ExpedienteId = id })
            : NotFound();

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Reportes)]
    public async Task<IActionResult> Reportes(CancellationToken cancellationToken)
    {
        if ((await authorization.AuthorizeAsync(User, PortalPolicies.ConsultarPanelAdministrativo)).Succeeded)
            return RedirectToAction("Index", "Administracion");
        var isAdministrator = (await authorization.AuthorizeAsync(User, PortalPolicies.Administrador)).Succeeded;
        var scope = isAdministrator ? null : await ActiveAssignmentsAsync(cancellationToken);
        return View(await workflows.GetReportsAsync(scope, cancellationToken));
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Trabajador)]
    public async Task<IActionResult> Observaciones(Guid id, CancellationToken cancellationToken) =>
        await CanReviewAsync(id, cancellationToken)
            ? View(new OperatorObservationViewModel { ExpedienteId = id })
            : NotFound();

    private async Task<IReadOnlyCollection<Guid>> ActiveAssignmentsAsync(CancellationToken cancellationToken) =>
        await account.GetUserAsync() is { } worker ? await assignments.GetActiveAsync(worker.Id, cancellationToken) : [];

    private async Task<bool> CanReviewAsync(Guid id, CancellationToken cancellationToken) =>
        await workflows.CanReviewAsync(id, await ActiveAssignmentsAsync(cancellationToken), cancellationToken);
}
