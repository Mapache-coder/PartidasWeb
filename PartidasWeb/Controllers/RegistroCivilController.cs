using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize(Policy = "Ciudadano")]
public sealed class RegistroCivilController(MvcWorkflowServices workflows) : Controller
{
    [HttpGet]
    public IActionResult Buscar() => View(new ActaSearchViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Buscar(ActaSearchViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await workflows.FindActaAsync(model, cancellationToken);
        model.Results = result is null ? [] : [result];
        return View(model);
    }

    [HttpGet]
    public IActionResult Solicitar() => View(new CreateExpedienteViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Solicitar(CreateExpedienteViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ciudadanoId = User.FindFirst("Dni")?.Value;
        if (string.IsNullOrWhiteSpace(ciudadanoId))
        {
            return Forbid();
        }

        var expediente = await workflows.CreateExpedienteAsync(model, ciudadanoId, cancellationToken);
        return RedirectToAction(nameof(Seguimiento), new { id = expediente!.ExpedienteId });
    }

    [HttpGet]
    public async Task<IActionResult> Seguimiento(CancellationToken cancellationToken) =>
        View(await workflows.GetCitizenExpedientesAsync(User.FindFirst("Dni")?.Value ?? string.Empty, cancellationToken));

    [HttpGet]
    public IActionResult Subsanacion(Guid id) => View(new SubsanacionViewModel { ExpedienteId = id });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Subsanacion(SubsanacionViewModel model) =>
        ModelState.IsValid ? RedirectToAction(nameof(Seguimiento)) : View(model);

    [HttpGet]
    public IActionResult Alertas() => View();

    [HttpGet]
    public IActionResult Descargar(Guid id) => NotFound();
}
