using System.Text;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PagosSatController(PagosSatV2 pagos, PortalAccount cuenta) : Controller
{
    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Orden(Guid id, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user || !await pagos.EsPropioAsync(user.Id, id, ct))
            return NotFound();
        var orden = await pagos.ConsultarExpedientePropioAsync(user.Id, id, ct);
        PortalAuditMiddleware.SetExpediente(HttpContext, id);
        return View(new PaginaOrdenSat(id, orden, Guid.NewGuid()));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Emitir(Guid id, Guid clave, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await cuenta.GetUserAsync() is not { } user)
            return NotFound();
        var result = await pagos.EmitirAsync(user.Id, id, clave, PortalAuditMiddleware.GetCorrelation(HttpContext), ct);
        Registrar(result);
        if (!result.Exito)
            return result.Codigo == "RECURSO_NO_DISPONIBLE" ? NotFound() : Conflict("La orden no está disponible para emisión.");
        return RedirectToAction(nameof(Imprimir), new { referencia = result.Orden!.Referencia });
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Imprimir(string? referencia, CancellationToken ct)
    {
        if (await OrdenPropiaAsync(referencia, ct) is not { } orden)
            return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, orden.ExpedienteId);
        return View("Orden", new PaginaOrdenSat(orden.ExpedienteId, orden, Guid.NewGuid()));
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Codigo(string? referencia, CancellationToken ct)
    {
        if (await OrdenPropiaAsync(referencia, ct) is not { } orden)
            return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, orden.ExpedienteId);
        return Content(Codigo128Sat.Renderizar(orden.Referencia), "image/svg+xml", Encoding.UTF8);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CajaSatPago)]
    public async Task<IActionResult> Caja(string? referencia, CancellationToken ct)
    {
        if (referencia is null)
            return View(new PaginaCajaSat(null, Guid.NewGuid()));
        if (PagosSatV2.LimpiarReferencia(referencia) is not { } key ||
            await pagos.ConsultarCajaAsync(key, ct) is not { } orden)
            return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, orden.ExpedienteId);
        return View(new PaginaCajaSat(orden, Guid.NewGuid()));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CajaSatPago)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecibirEvidencia(string? comprobante, CancellationToken ct)
    {
        var result = await pagos.RecibirEvidenciaTardiaAsync(comprobante, PortalAuditMiddleware.GetCorrelation(HttpContext), ct);
        Registrar(result);
        if (!result.Exito)
            return BadRequest("No se acreditó la evidencia tardía del SAT simulado.");

        TempData["ResultadoEvidenciaSat"] = result.Codigo == "PAGO_CONFIRMADO"
            ? "El pago ya estaba confirmado." : "La evidencia se conservó para conciliación excepcional.";
        return RedirectToAction(nameof(Caja), new { referencia = result.Orden!.Referencia });
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CajaSatPago)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(string referencia, Guid expedienteId, string importe, string moneda,
        Guid clave, AccionSatV2? accion, CancellationToken ct)
    {
        if (!ModelState.IsValid || accion is null or AccionSatV2.Vencer ||
            !decimal.TryParse(importe, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
            return BadRequest();
        var result = await pagos.OperarAsync(new(referencia, expedienteId, amount, moneda, clave,
            PortalAuditMiddleware.GetCorrelation(HttpContext), accion.Value), ct);
        Registrar(result);
        if (!result.Exito)
            return result.Codigo == "RECURSO_NO_DISPONIBLE" ? NotFound() : Conflict("La operación no coincide con el estado o los datos de la orden.");
        return RedirectToAction(nameof(Caja), new { referencia = result.Orden!.Referencia });
    }

    private async Task<OrdenSatVista?> OrdenPropiaAsync(string? referencia, CancellationToken ct) =>
        PagosSatV2.LimpiarReferencia(referencia) is { } key && await cuenta.GetUserAsync() is { } user
            ? await pagos.ConsultarPropiaAsync(user.Id, key, ct) : null;

    private void Registrar(ResultadoSat result)
    {
        var outcome = result.Codigo is "PAGO_INCIERTO" or "CONCILIACION_EXCEPCIONAL" ? ResultadoAuditoria.Pendiente
            : result.Exito ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo;
        PortalAuditMiddleware.SetOutcome(HttpContext, outcome, result.Codigo);
        if (result.Exito && result.Orden is { } orden)
            PortalAuditMiddleware.SetExpediente(HttpContext, orden.ExpedienteId);
    }
}

public sealed record PaginaOrdenSat(Guid ExpedienteId, OrdenSatVista? Orden, Guid Clave);
public sealed record PaginaCajaSat(OrdenSatVista? Orden, Guid Clave);
