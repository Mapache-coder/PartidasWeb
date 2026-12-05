using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;
using System.Security.Claims;

namespace PartidasWeb.Controllers;

public sealed class CuentaController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    CitizenIdentity identity,
    CitizenSessionStore sessions,
    PublicIdentityMailQueue publicMail,
    CitizenAccountChanges cambios) : Controller
{
    private const string LoginRejected = "No se pudo validar el usuario o el perfil seleccionado.";
    private const string CodeRejected = "No se pudo verificar el código de acceso.";
    private Guid Correlation => PortalAuditMiddleware.GetCorrelation(HttpContext);

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Login(string? returnUrl = null, LoginProfile? profile = null, Guid? aviso = null)
    {
        if (aviso.HasValue)
        {
            var clave = profile == LoginProfile.PersonalMunicipal ? "ActivacionMunicipal" : "CambioContrasena";
            if (TempData.Peek(clave) as string == aviso.Value.ToString("N"))
            {
                TempData.Remove(clave);
                ViewData["CuentaEstado"] = profile == LoginProfile.PersonalMunicipal
                    ? "Tu contraseña quedó establecida. Ya puedes iniciar sesión."
                    : "Tu contraseña quedó actualizada. Inicia sesión con la nueva contraseña.";
            }
        }
        return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null, Profile = profile ?? LoginProfile.Ciudadano });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return RejectLogin(model);

        var citizen = model.Profile == LoginProfile.Ciudadano;
        if (citizen && (!identity.Enabled || !CitizenIdentity.IsDni(model.UserName)))
            return RejectLogin(model);

        var user = await userManager.FindByNameAsync(model.UserName);
        if (!citizen)
            user ??= await userManager.FindByEmailAsync(model.UserName);
        if (user is null || (citizen
            ? user.Dni != model.UserName || !await userManager.IsInRoleAsync(user, ApplicationRoles.Ciudadano)
            : !await HasInstitutionalRoleAsync(user)))
            return RejectLogin(model);

        var result = await signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return RejectLogin(model);

        var returnUrl = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : null;
        if (citizen)
        {
            if (await identity.VerifyLegacyAccountAsync(user, model.FechaEmision))
            {
                var link = await identity.SendLinkAsync(user, IdentityChallengePurpose.ConfirmEmail,
                    Url.Action(nameof(ConfirmEmail))!, Correlation, cancellationToken);
                ReportDelivery(link, "RECOTEJO_PENDIENTE");
                return RedirectToAction(nameof(ResendConfirmation), new { requested = true });
            }
            if (!CitizenIdentity.CanUseCitizenAccount(user))
                return RejectLogin(model);
            var (context, outcome) = await identity.StartOtpAsync(user, returnUrl, Correlation, cancellationToken);
            if (context is null)
            {
                if (outcome == IdentityFlowResult.OtpBlocked)
                    Report(ResultadoAuditoria.Rechazo, "OTP_BLOQUEADO");
                return RejectLogin(model);
            }

            ReportDelivery(outcome, "OTP_INICIADO");
            return View("VerifyCode", new CitizenOtpViewModel { Context = context });
        }

        // Preserve Identity's requirement if an existing institutional account has a second factor configured.
        if (await userManager.GetTwoFactorEnabledAsync(user) &&
            (await userManager.GetValidTwoFactorProvidersAsync(user)).Count > 0 &&
            !await signInManager.IsTwoFactorClientRememberedAsync(user))
            return RejectLogin(model);

        return await CompleteSignInAsync(user, CitizenIdentity.InstitutionalProfile, returnUrl);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> VerifyCode(CitizenOtpViewModel model, CancellationToken cancellationToken)
    {
        if (model.Context is { Length: > 0 and <= 2048 })
        {
            var code = ModelState.IsValid ? model.Code : string.Empty;
            var (user, returnUrl, blocked) = await identity.ConsumeOtpAsync(model.Context, code, cancellationToken);
            if (user is not null)
                return await CompleteSignInAsync(user, CitizenIdentity.CitizenProfile, returnUrl);
            if (blocked)
                Report(ResultadoAuditoria.Rechazo, "OTP_BLOQUEADO");
        }
        Report(ResultadoAuditoria.Rechazo, "OTP_RECHAZADO");
        ModelState.AddModelError(string.Empty, CodeRejected);
        return View(new CitizenOtpViewModel { Context = model.Context });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResendCode([FromForm] string context, CancellationToken cancellationToken)
    {
        var (nextContext, outcome) = context is { Length: > 0 and <= 2048 }
            ? await identity.ResendOtpAsync(context, Correlation, cancellationToken)
            : (string.Empty, IdentityFlowResult.Rejected);
        ReportDelivery(outcome, "OTP_REENVIO");
        ViewData["Status"] = "Si corresponde, recibirás un nuevo código.";
        return View("VerifyCode", new CitizenOtpViewModel { Context = nextContext });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await identity.RegisterAsync(model, cancellationToken);
        if (user is null)
        {
            Report(ResultadoAuditoria.Rechazo, "ALTA_RECHAZADA");
            ModelState.AddModelError(string.Empty, "No se pudo crear la cuenta con los datos proporcionados.");
            return View(model);
        }

        var outcome = await identity.SendLinkAsync(user, IdentityChallengePurpose.ConfirmEmail,
            Url.Action(nameof(ConfirmEmail))!, Correlation, cancellationToken);
        Report(ResultadoAuditoria.Exito, "ALTA_CREADA");
        PortalAuditMiddleware.SetMailOutcome(HttpContext, outcome);
        return RedirectToAction(nameof(ResendConfirmation), new { requested = true });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResendConfirmation(bool requested = false, bool checkedLink = false)
    {
        if (requested)
            ViewData["Status"] = "Si corresponde, recibirás un enlace para confirmar tu correo.";
        if (checkedLink)
            ViewData["Status"] = "Si el enlace era válido, tu correo quedó confirmado.";
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult ResendConfirmation(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        QueuePublicMail(model.Email, IdentityChallengePurpose.ConfirmEmail, nameof(ConfirmEmail), "SOLICITUD_CONFIRMACION");
        return RedirectToAction(nameof(ResendConfirmation), new { requested = true });
    }

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ConfirmEmail()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View(new AccountLinkViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ConfirmEmail(AccountLinkViewModel model, CancellationToken cancellationToken)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var confirmed = ModelState.IsValid && await identity.ConsumeLinkAsync(model.Token,
            IdentityChallengePurpose.ConfirmEmail, null, cancellationToken);
        Report(confirmed ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo,
            confirmed ? "CORREO_CONFIRMADO" : "ENLACE_RECHAZADO");
        return RedirectToAction(nameof(ResendConfirmation), new { checkedLink = true });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        QueuePublicMail(model.Email, IdentityChallengePurpose.ResetPassword, nameof(ResetPassword), "SOLICITUD_RECUPERACION");
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ResetPassword()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View(new ResetPasswordViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!ModelState.IsValid)
            return View(model);
        var changed = await identity.ConsumeLinkAsync(model.Token, IdentityChallengePurpose.ResetPassword,
            model.Password, cancellationToken);
        Report(changed ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo,
            changed ? "CONTRASENA_RESTABLECIDA" : "RECUPERACION_RECHAZADA");
        ViewData["PasswordSubmitted"] = true;
        ViewData["PasswordChanged"] = changed;
        return View("ForgotPasswordConfirmation");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        if (await SesionActualAsync() is { } actual)
            await sessions.RevokeAsync(actual.Id, actual.User, HttpContext.RequestAborted);
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, Authorize(Policy = PortalPolicies.Ciudadano), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Perfil() =>
        await userManager.GetUserAsync(User) is { } user
            ? View(new PerfilCiudadano(user.Dni, user.NombreCompleto, user.Email)) : NotFound();

    [HttpPost, Authorize(Policy = PortalPolicies.Ciudadano), ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasena(CambioContrasenaCiudadana model, CancellationToken ct)
    {
        if (!ModelState.IsValid || await SesionActualAsync() is not { } sesion)
            return BadRequest();
        var result = await cambios.ChangePasswordAsync(sesion.User, sesion.Id, model.Actual, model.Nueva, ct);
        Report(result.Succeeded ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo,
            result.Succeeded ? "CONTRASENA_CAMBIADA" : "CAMBIO_CONTRASENA_RECHAZADO");
        if (!result.Succeeded)
        {
            TempData["PerfilEstado"] = "No se pudo cambiar la contraseña. Comprueba la contraseña actual y la política de contraseñas.";
            return RedirectToAction(nameof(Perfil));
        }
        await signInManager.SignOutAsync();
        var aviso = Guid.NewGuid();
        TempData["CambioContrasena"] = aviso.ToString("N");
        return RedirectToAction(nameof(Login), new { aviso });
    }

    [HttpPost, Authorize(Policy = PortalPolicies.Ciudadano), ValidateAntiForgeryToken]
    public async Task<IActionResult> SolicitarCambioCorreo(CambioCorreoCiudadano model, CancellationToken ct)
    {
        if (!ModelState.IsValid || await SesionActualAsync() is not { } sesion)
            return BadRequest();
        var result = await cambios.StartEmailAsync(sesion.User, model.Correo, model.Actual, sesion.Id,
            Url.Action(nameof(ConfirmarCambioCorreo))!, Correlation, ct);
        Report(result == "ENLACE_ENVIADO" ? ResultadoAuditoria.Pendiente : ResultadoAuditoria.Rechazo, result);
        TempData["PerfilEstado"] = result switch
        {
            "ENLACE_ENVIADO" or "ENVIO_INCIERTO" => "Si recibes el enlace en el nuevo correo, confírmalo en los próximos 30 minutos.",
            "LIMITE_ENVIO" or "CAMBIO_BLOQUEADO" => "Por seguridad, espera antes de solicitar otro enlace.",
            _ => "No se pudo iniciar el cambio de correo con los datos ingresados."
        };
        return RedirectToAction(nameof(Perfil));
    }

    [HttpGet, Authorize(Policy = PortalPolicies.Ciudadano), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ConfirmarCambioCorreo()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View(new AccountLinkViewModel());
    }

    [HttpPost, Authorize(Policy = PortalPolicies.Ciudadano), ValidateAntiForgeryToken,
     ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ConfirmarCambioCorreo(AccountLinkViewModel model, CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var success = ModelState.IsValid && await SesionActualAsync() is { } sesion &&
            await cambios.ConfirmEmailAsync(sesion.User, sesion.Id, model.Token, Correlation, ct);
        Report(success ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo, success ? "CORREO_CAMBIADO" : "CAMBIO_CORREO_RECHAZADO");
        if (success)
        {
            await signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }
        TempData["PerfilEstado"] = "El enlace no está disponible. Solicita uno nuevo si corresponde.";
        return RedirectToAction(nameof(Perfil));
    }

    [HttpGet, Authorize, SinRenovacionCiudadana, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> EstadoSesion(CancellationToken ct) =>
        await SesionActualAsync() is { } sesion && await sessions.RemainingAsync(sesion.Id, sesion.User, sesion.Municipal, ct) is { } restante
            ? Json(new { restante }) : Unauthorized();

    [HttpPost, Authorize, ValidateAntiForgeryToken, SinRenovacionCiudadana]
    public async Task<IActionResult> ContinuarSesion(CancellationToken ct)
    {
        if (await SesionActualAsync() is not { } sesion ||
            !await sessions.RecordActivityAsync(sesion.Id, sesion.User, ct, sesion.Municipal))
            return Unauthorized();
        return Json(new { restante = await sessions.RemainingAsync(sesion.Id, sesion.User, sesion.Municipal, ct) });
    }

    private async Task<(Guid Id, string User, bool Municipal)?> SesionActualAsync()
    {
        var ticket = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        var perfil = User.FindFirstValue(CitizenIdentity.ProfileClaim);
        if (perfil is not (CitizenIdentity.CitizenProfile or CitizenIdentity.InstitutionalProfile) ||
            CitizenSessionStore.ReadId(ticket.Properties) is not { } id ||
            await userManager.GetUserAsync(User) is not { } user ||
            (perfil == CitizenIdentity.InstitutionalProfile ? !await HasInstitutionalRoleAsync(user) : !CitizenIdentity.CanUseCitizenAccount(user)) ||
            await userManager.IsLockedOutAsync(user))
            return null;
        return (id, user.Id, perfil == CitizenIdentity.InstitutionalProfile);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccesoDenegado() => View();

    private IActionResult RejectLogin(LoginViewModel model)
    {
        Report(ResultadoAuditoria.Rechazo, "ACCESO_RECHAZADO");
        ModelState.Clear();
        ModelState.AddModelError(string.Empty, LoginRejected);
        return View(nameof(Login), new LoginViewModel
        {
            Profile = model.Profile == LoginProfile.PersonalMunicipal ? model.Profile : LoginProfile.Ciudadano,
            ReturnUrl = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : null
        });
    }

    private async Task<IActionResult> CompleteSignInAsync(ApplicationUser user, string profile, string? returnUrl)
    {
        var properties = new AuthenticationProperties();
        var sessionId = await sessions.CreateAsync(user.Id, HttpContext.RequestAborted, profile == CitizenIdentity.InstitutionalProfile);
        properties.SetString(CitizenSessionStore.TicketKey, sessionId.ToString("N"));
        await signInManager.SignInWithClaimsAsync(user, properties, [new Claim(CitizenIdentity.ProfileClaim, profile)]);
        Report(ResultadoAuditoria.Exito, "SESION_EMITIDA");
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home")!;
    }

    private void Report(ResultadoAuditoria result, string code) => PortalAuditMiddleware.SetOutcome(HttpContext, result, code);

    private void ReportDelivery(IdentityFlowResult result, string code)
    {
        Report(result == IdentityFlowResult.Rejected ? ResultadoAuditoria.Rechazo : ResultadoAuditoria.Pendiente, code);
        PortalAuditMiddleware.SetMailOutcome(HttpContext, result);
    }

    private void QueuePublicMail(string email, IdentityChallengePurpose purpose, string action, string code)
    {
        Report(ResultadoAuditoria.Pendiente, code);
        if (!publicMail.TryEnqueue(email, purpose, Url.Action(action)!, Correlation))
            PortalAuditMiddleware.SetMailOutcome(HttpContext, ResultadoAuditoria.Pendiente, "COLA_NO_DISPONIBLE");
    }

    private async Task<bool> HasInstitutionalRoleAsync(ApplicationUser user)
    {
        if (user.MunicipalDeshabilitado || user.ActivacionMunicipalPendiente) return false;
        var roles = await userManager.GetRolesAsync(user);
        return roles.Contains(ApplicationRoles.OperadorMesaPartes, StringComparer.Ordinal)
            || roles.Contains(ApplicationRoles.Registrador, StringComparer.Ordinal)
            || roles.Contains(ApplicationRoles.Administrador, StringComparer.Ordinal)
            || roles.Contains(ApplicationRoles.CajeroSat, StringComparer.Ordinal);
    }
}
