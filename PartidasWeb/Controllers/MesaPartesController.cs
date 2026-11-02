using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize(Policy = "OperadorMesaPartes")]
public sealed class MesaPartesController(MvcWorkflowServices workflows) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Bandeja(InboxFilterViewModel filter, CancellationToken cancellationToken)
    {
        filter.Items = await workflows.GetOperatorInboxAsync(filter, cancellationToken);
        return View(filter);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Validar(Guid? id, CancellationToken cancellationToken) =>
        View(await workflows.GetPublicValidationAsync(id, User.Identity?.IsAuthenticated == true && (User.IsInRole("OperadorMesaPartes") || User.IsInRole("Registrador") || User.IsInRole("Administrador")), cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Validar(OperatorDecisionViewModel model) =>
        ModelState.IsValid ? RedirectToAction(nameof(Bandeja)) : View(model);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Observaciones(OperatorObservationViewModel model) =>
        ModelState.IsValid ? RedirectToAction(nameof(Bandeja)) : View(model);

    [HttpGet]
    public IActionResult Ocr(Guid id) => View(new OcrReviewViewModel { ExpedienteId = id, Estado = EstadoOcr.Pendiente });

    [HttpGet]
    public IActionResult Duplicidad(Guid id) => View(new DuplicateReviewViewModel { ExpedienteId = id });

    [HttpGet]
    public async Task<IActionResult> Reportes(CancellationToken cancellationToken) => View(await workflows.GetReportsAsync(cancellationToken));

    [HttpGet]
    public IActionResult Observaciones(Guid id) => View(new OperatorObservationViewModel { ExpedienteId = id, FechaLimite = DateTime.Today.AddDays(5) });
}
