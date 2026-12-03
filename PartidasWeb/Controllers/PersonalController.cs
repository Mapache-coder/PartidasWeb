using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize(Policy = PortalPolicies.GestionarPersonal)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PersonalController(PersonalMunicipal personal, PortalAccount cuenta, SmtpIdentityMail transporte,
    IOptions<IdentityMailOptions> correo) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int pagina, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        ViewData["Pagina"] = Math.Clamp(pagina, 1, 10_000);
        return View(await personal.ListarAsync(actor.Id, pagina, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(string? id, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        if (id is null) return View(new CambioPersonal());
        if (string.Equals(id, actor.Id, StringComparison.OrdinalIgnoreCase)) return Forbid();
        return await personal.ConsultarAsync(actor.Id, id, ct) is { } modelo ? View(modelo) : NotFound();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(CambioPersonal cambio, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Editar", cambio);
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        var result = await personal.CambiarAsync(actor.Id, cambio, Correlacion, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, result.Exito ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo, result.Codigo);
        return result.Exito ? RedirectToAction(nameof(Editar), new { id = result.Id }) : Conflict("No se autorizó el cambio de personal.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarAcceso(string id, string? motivo, CancellationToken ct)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(motivo)) return BadRequest();
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        var config = correo.Value;
        if (!config.Enabled || !Uri.TryCreate(config.PublicOrigin, UriKind.Absolute, out var origin)) return StatusCode(503);
        var result = await personal.SolicitarAccesoAsync(actor.Id, id, motivo, Correlacion, ct);
        if (result.Acceso is not { } acceso) return NotFound();
        var token = WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new AccesoMunicipal(id, acceso.Token)));
        var ruta = Url.Action(nameof(ConfirmarAcceso))!;
        var enlace = new Uri(origin, ruta + "#token=" + token);
        var enviado = await transporte.EnviarAccesoMunicipalAsync(acceso.Destino, enlace.AbsoluteUri, Correlacion, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, enviado == IdentityMailResult.Accepted ? ResultadoAuditoria.Exito : ResultadoAuditoria.Error,
            enviado == IdentityMailResult.Accepted ? "ACCESO_SMTP_ACEPTADO" : enviado == IdentityMailResult.Uncertain ? "ACCESO_SMTP_INCIERTO" : "ACCESO_SMTP_RECHAZADO");
        if (enviado != IdentityMailResult.Accepted) return StatusCode(503, "El transporte no confirmó el aviso de acceso.");
        TempData["AccesoEnviado"] = "El transporte aceptó el aviso de acceso.";
        return RedirectToAction(nameof(Editar), new { id });
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ConfirmarAcceso() => View(new ResetPasswordViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarAcceso(ResetPasswordViewModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(new ResetPasswordViewModel());
        AccesoMunicipal? acceso;
        try { acceso = JsonSerializer.Deserialize<AccesoMunicipal>(WebEncoders.Base64UrlDecode(modelo.Token)); }
        catch (Exception error) when (error is FormatException or JsonException) { acceso = null; }
        if (acceso is not { Destino.Length: > 0 and <= 450, Token: not null } ||
            !await personal.CompletarAccesoAsync(acceso.Destino, acceso.Token, modelo.Password, Correlacion, ct))
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "ACCESO_MUNICIPAL_INVALIDO");
            return BadRequest("El enlace o la contraseña no son válidos.");
        }
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "ACCESO_MUNICIPAL_CONFIRMADO");
        return RedirectToAction("Login", "Cuenta", new { profile = LoginProfile.PersonalMunicipal });
    }

    private Guid Correlacion => PortalAuditMiddleware.GetCorrelation(HttpContext);
}
