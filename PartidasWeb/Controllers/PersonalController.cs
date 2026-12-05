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
    public async Task<IActionResult> Editar(string? id, CancellationToken ct, Guid? aviso = null)
    {
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        if (id is null) return View(new CambioPersonal());
        if (string.Equals(id, actor.Id, StringComparison.OrdinalIgnoreCase)) return Forbid();
        if (await personal.ConsultarAsync(actor.Id, id, ct) is not { } modelo) return NotFound();
        if (aviso.HasValue && TempData.Peek("PersonalDestino") as string == DestinoAviso(actor.Id, id, aviso.Value))
        {
            TempData.Remove("PersonalDestino");
            ViewData["PersonalExito"] = TempData["PersonalExito"] as string;
        }
        return View(modelo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(CambioPersonal cambio, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Editar", cambio);
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        var result = await personal.CambiarAsync(actor.Id, cambio, Correlacion, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, result.Exito ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo, result.Codigo);
        if (!result.Exito) return Conflict("No se autorizó el cambio de personal.");
        var mensaje = string.IsNullOrEmpty(cambio.Id)
            ? "Se creó la cuenta municipal. Envía el enlace de acceso para que la persona establezca su contraseña."
            : "Se guardaron los cambios de la cuenta. Si cambiaron los permisos, la persona debe iniciar sesión nuevamente.";
        return ConfirmarResultado(actor.Id, result.Id!, mensaje);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarAcceso(string id, string? motivo, CancellationToken ct)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(motivo)) return BadRequest();
        if (await cuenta.GetUserAsync() is not { } actor) return Forbid();
        var config = correo.Value;
        if (!config.Enabled || !Uri.TryCreate(config.PublicOrigin, UriKind.Absolute, out var origin))
            return await MostrarErrorEnvioAsync(actor.Id, id, "El envío de enlaces de acceso no está disponible en este momento.", ct);
        var result = await personal.SolicitarAccesoAsync(actor.Id, id, motivo, Correlacion, ct);
        if (result.Acceso is not { } acceso) return NotFound();
        var token = WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new AccesoMunicipal(id, acceso.Token)));
        var ruta = Url.Action(nameof(ConfirmarAcceso))!;
        var enlace = new Uri(origin, ruta + "#token=" + token);
        var enviado = await transporte.EnviarAccesoMunicipalAsync(acceso.Destino, enlace.AbsoluteUri, Correlacion, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, enviado == IdentityMailResult.Accepted ? ResultadoAuditoria.Exito : ResultadoAuditoria.Error,
            enviado == IdentityMailResult.Accepted ? "ACCESO_SMTP_ACEPTADO" : enviado == IdentityMailResult.Uncertain ? "ACCESO_SMTP_INCIERTO" : "ACCESO_SMTP_RECHAZADO");
        if (enviado != IdentityMailResult.Accepted)
            return await MostrarErrorEnvioAsync(actor.Id, id, enviado == IdentityMailResult.Uncertain
                ? "El servicio de correo no confirmó la recepción del enlace. Comprueba si llegó antes de volver a enviarlo."
                : "El servicio de correo no aceptó el enlace de acceso. Intenta enviarlo más tarde.", ct);
        return ConfirmarResultado(actor.Id, id, "El servicio de correo aceptó el enlace de acceso para su envío.");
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
        var aviso = Guid.NewGuid();
        TempData["ActivacionMunicipal"] = aviso.ToString("N");
        return RedirectToAction("Login", "Cuenta", new { profile = LoginProfile.PersonalMunicipal, aviso });
    }

    private RedirectToActionResult ConfirmarResultado(string actor, string id, string mensaje)
    {
        var aviso = Guid.NewGuid();
        TempData["PersonalDestino"] = DestinoAviso(actor, id, aviso);
        TempData["PersonalExito"] = mensaje;
        return RedirectToAction(nameof(Editar), new { id, aviso });
    }

    private async Task<IActionResult> MostrarErrorEnvioAsync(string actor, string id, string mensaje, CancellationToken ct)
    {
        if (await personal.ConsultarAsync(actor, id, ct) is not { } modelo)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, mensaje);
        ViewData["PersonalError"] = mensaje;
        Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return View(nameof(Editar), modelo);
    }

    private static string DestinoAviso(string actor, string id, Guid aviso) => $"{actor}:{id}:{aviso:N}";

    private Guid Correlacion => PortalAuditMiddleware.GetCorrelation(HttpContext);
}
