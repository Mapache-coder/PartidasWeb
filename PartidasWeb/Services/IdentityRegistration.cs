using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public static class IdentityRegistration
{
    public static void AddV2Identity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IReniecSimulator, DevelopmentReniecSimulator>();
        services.AddScoped<CitizenIdentity>();
        services.AddScoped<CitizenSessionStore>();
        services.AddScoped<CitizenSessionActivityFilter>();
        services.AddSingleton<PortalAuditWriter>();
        services.AddSingleton<PublicIdentityMailQueue>();
        services.AddHostedService(provider => provider.GetRequiredService<PublicIdentityMailQueue>());
        services.AddScoped<IIdentityMail, SmtpIdentityMail>();
        services.AddOptions<IdentityMailOptions>()
            .Bind(configuration)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<IdentityMailOptions>, IdentityMailOptionsValidator>();
        services.Configure<ConfirmationTokenOptions>(token =>
        {
            token.Name = ConfirmationTokenOptions.ProviderName;
            token.TokenLifespan = CitizenIdentity.ConfirmationLifetime;
        });
        services.Configure<RecoveryTokenOptions>(token =>
        {
            token.Name = RecoveryTokenOptions.ProviderName;
            token.TokenLifespan = CitizenIdentity.RecoveryLifetime;
        });

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Tokens.EmailConfirmationTokenProvider = ConfirmationTokenOptions.ProviderName;
                options.Tokens.PasswordResetTokenProvider = RecoveryTokenOptions.ProviderName;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<IdentityDbContext>()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<PortalClaimsFactory>()
            .AddTokenProvider<ConfirmationTokenProvider>(ConfirmationTokenOptions.ProviderName)
            .AddTokenProvider<RecoveryTokenProvider>(RecoveryTokenOptions.ProviderName);
        services.PostConfigure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.Zero;
            var previous = options.OnRefreshingPrincipal;
            options.OnRefreshingPrincipal = async context =>
            {
                if (previous is not null)
                    await previous(context);
                var profile = context.CurrentPrincipal?.FindFirst(CitizenIdentity.ProfileClaim);
                if (profile is not null && context.NewPrincipal?.Identity is System.Security.Claims.ClaimsIdentity identity)
                    identity.AddClaim(profile);
            };
        });
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Cuenta/Login";
            options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
            options.SlidingExpiration = true;
            var validateStamp = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                var wasCitizen = context.Principal?.FindFirstValue(CitizenIdentity.ProfileClaim) == CitizenIdentity.CitizenProfile;
                await validateStamp(context);
                var principal = context.Principal;
                if (wasCitizen && principal is null)
                    PortalAuditMiddleware.SetOutcome(context.HttpContext, ResultadoAuditoria.Rechazo, "SESION_CIUDADANA_REVOCADA");
                if (principal?.FindFirstValue(CitizenIdentity.ProfileClaim) != CitizenIdentity.CitizenProfile)
                    return;

                var http = context.HttpContext;
                var sessions = http.RequestServices.GetRequiredService<CitizenSessionStore>();
                if (CitizenSessionStore.ReadId(context.Properties) is { } id &&
                    principal.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId &&
                    await sessions.IsActiveAsync(id, userId, http.RequestAborted))
                    return;

                context.RejectPrincipal();
                context.ShouldRenew = false;
                await http.SignOutAsync(IdentityConstants.ApplicationScheme);
                PortalAuditMiddleware.SetOutcome(http, ResultadoAuditoria.Rechazo,
                    "SESION_CIUDADANA_INACTIVA");
            };
        });
    }
}
