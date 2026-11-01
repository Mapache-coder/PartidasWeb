using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize(Policy = "OperadorMesaPartes")]
public sealed class MesaPartesController(MvcWorkflowServices workflows) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Bandeja(CancellationToken cancellationToken) =>
        View(await workflows.GetOperatorInboxAsync(cancellationToken));

    [HttpGet]
    public IActionResult Validar(Guid id) => View(new OperatorDecisionViewModel { ExpedienteId = id });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Validar(OperatorDecisionViewModel model) =>
        ModelState.IsValid ? RedirectToAction(nameof(Bandeja)) : View(model);

    [HttpGet]
    public IActionResult Ocr(Guid id) => View(model: id);

    [HttpGet]
    public IActionResult Duplicidad(Guid id) => View(model: id);

    [HttpGet]
    public IActionResult Reportes() => View();

    [HttpGet]
    public IActionResult Observaciones(Guid id) => View(new OperatorDecisionViewModel { ExpedienteId = id });
}
