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
    PublicIdentityMailQueue publicMail) : Controller
{
    private const string LoginRejected = "No se pudo validar el usuario o el perfil seleccionado.";
    private const string CodeRejected = "No se pudo verificar el código de acceso.";
    private Guid Correlation => PortalAuditMiddleware.GetCorrelation(HttpContext);

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null, LoginProfile? profile = null) =>
        View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null, Profile = profile ?? LoginProfile.Ciudadano });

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
        return View("ForgotPasswordConfirmation");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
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
        if (profile == CitizenIdentity.CitizenProfile)
        {
            var sessionId = await sessions.CreateAsync(user.Id, HttpContext.RequestAborted);
            properties.SetString(CitizenSessionStore.TicketKey, sessionId.ToString("N"));
        }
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
