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

    [HttpGet]
    public async Task<IActionResult> Index(TipoActa? tipo, EstadoExpediente? estado, CancellationToken cancellationToken) =>
        View(new ActaListViewModel { TipoActa = tipo, Estado = estado, Items = await workflows.GetActasAsync(tipo, estado, cancellationToken) });

    [HttpGet]
    public IActionResult Create() => View(new ActaEditViewModel { Anio = (short)DateTime.UtcNow.Year });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ActaEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);
        var ciudadanoId = User.FindFirst("Dni")?.Value;
        if (string.IsNullOrWhiteSpace(ciudadanoId))
            return Forbid();
        var acta = await workflows.CreateActaAsync(model, ciudadanoId, cancellationToken);
        return RedirectToAction(nameof(Details), new { id = acta.ActaRegistralId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var acta = await workflows.GetActaDetailsAsync(id, true, cancellationToken);
        return acta is null ? NotFound() : View(new ActaEditViewModel
        {
            ActaRegistralId = acta.ActaRegistralId,
            TipoActa = acta.TipoActa,
            NumeroActa = acta.NumeroActa,
            Anio = acta.Anio,
            TitularPrincipal = acta.TitularPrincipal,
            TitularSecundario = acta.TitularSecundario,
            DniTitularPrincipal = acta.DniTitularPrincipal,
            DniTitularSecundario = acta.DniTitularSecundario,
            RowVersion = acta.RowVersion
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ActaEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);
        if (!await workflows.UpdateActaAsync(model, cancellationToken))
        {
            ModelState.AddModelError(string.Empty, "No fue posible actualizar el acta. Puede haber sido modificada o no existir.");
            return View(model);
        }
        return RedirectToAction(nameof(Details), new { id = model.ActaRegistralId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var acta = await workflows.GetActaDetailsAsync(id, User.IsInRole("OperadorMesaPartes") || User.IsInRole("Registrador") || User.IsInRole("Administrador"), cancellationToken);
        return acta is null ? NotFound() : View(acta);
    }
}
