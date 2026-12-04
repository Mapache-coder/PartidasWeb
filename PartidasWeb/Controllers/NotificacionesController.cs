using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
[SinRenovacionCiudadana]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificacionesController(AvisosOperativos avisos, PortalAccount cuenta, IAuthorizationService permisos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(bool? leidos, CancellationToken ct)
    {
        if (await DestinatarioAsync() is not { } destinatario) return Forbid();
        ViewData["Leidos"] = leidos;
        ViewData["NoLeidos"] = await avisos.NoLeidosAsync(destinatario.Id, Institucional, ct);
        return View(await avisos.BandejaAsync(destinatario.Id, leidos, ct, Institucional));
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(Guid id, CancellationToken ct)
    {
        if (await DestinatarioAsync() is not { } destinatario) return Forbid();
        var aviso = await avisos.ConsultarAsync(destinatario.Id, id, Institucional, ct);
        return aviso is null ? NotFound() : View("Index", new[] { aviso });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Leer(Guid id, bool? leidos, CancellationToken ct)
    {
        if (await DestinatarioAsync() is not { } destinatario) return Forbid();
        if (!await avisos.LeerAsync(destinatario.Id, id, ct, Institucional)) return NotFound();
        TempData["ResultadoOperacion"] = "Notificación leída.";
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "LECTURA_CONFIRMADA");
        return RedirectToAction(nameof(Index), new { leidos });
    }

    private bool Institucional => User.FindFirstValue(CitizenIdentity.ProfileClaim) == CitizenIdentity.InstitutionalProfile;

    private async Task<ApplicationUser?> DestinatarioAsync()
    {
        if (!Institucional && !(await permisos.AuthorizeAsync(User, PortalPolicies.Ciudadano)).Succeeded)
            return null;
        return await cuenta.GetUserAsync();
    }
}
