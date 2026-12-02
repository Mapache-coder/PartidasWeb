using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Controllers;

public sealed class CuentaController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    ILogger<CuentaController> logger) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null, LoginProfile? profile = null) =>
        View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null, Profile = profile ?? LoginProfile.Ciudadano });

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByNameAsync(model.UserName)
            ?? await userManager.FindByEmailAsync(model.UserName);
        var profileRole = model.Profile == LoginProfile.Ciudadano
            ? ApplicationRoles.Ciudadano
            : null;
        if (user is null || profileRole is null && !await HasInstitutionalRoleAsync(user))
        {
            ModelState.AddModelError(string.Empty, "No se pudo validar el usuario o el perfil seleccionado.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(user, model.Password, false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "No se pudo validar el usuario o el perfil seleccionado.");
            return View(model);
        }

        if (profileRole is not null && !await userManager.IsInRoleAsync(user, profileRole))
        {
            await signInManager.SignOutAsync();
            ModelState.AddModelError(string.Empty, "No se pudo validar el usuario o el perfil seleccionado.");
            return View(model);
        }

        logger.LogInformation("Inicio de sesión exitoso para usuario {UserId}", user.Id);
        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl!) : RedirectToAction("Index", "Home")!;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Dni,
            Email = model.Email,
            Dni = model.Dni,
            NombreCompleto = model.NombreCompleto,
            EmailConfirmed = false
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            if (!await roleManager.RoleExistsAsync(ApplicationRoles.Ciudadano))
                await roleManager.CreateAsync(new IdentityRole(ApplicationRoles.Ciudadano));
            await userManager.AddToRoleAsync(user, ApplicationRoles.Ciudadano);
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Code == "DuplicateUserName" ? "El DNI ya se encuentra registrado." : "No se pudo crear la cuenta con los datos proporcionados.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is not null)
            logger.LogInformation("Solicitud de recuperación recibida para usuario {UserId}", user.Id);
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

    private async Task<bool> HasInstitutionalRoleAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return roles.Contains(ApplicationRoles.OperadorMesaPartes, StringComparer.Ordinal)
            || roles.Contains(ApplicationRoles.Registrador, StringComparer.Ordinal)
            || roles.Contains(ApplicationRoles.Administrador, StringComparer.Ordinal);
    }
}
