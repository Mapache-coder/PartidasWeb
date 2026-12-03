using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using System.Security.Claims;

namespace PartidasWeb.Services;

public static class PortalPolicies
{
    public const string Ciudadano = ApplicationRoles.Ciudadano;
    public const string Trabajador = ApplicationRoles.OperadorMesaPartes;
    public const string Firmante = ApplicationRoles.Registrador;
    public const string Administrador = ApplicationRoles.Administrador;
    public const string CajeroSat = ApplicationRoles.CajeroSat;
    public const string CatalogoLectura = "CatalogoRegistralLectura";
    public const string CatalogoEscritura = "CatalogoRegistralEscritura";
    public const string CatalogoAptitud = "CatalogoRegistralAptitud";
    public const string Reportes = "ReportesRegistroCivil";
    public const string CajaSatPago = "CajaSatPago";
    public const string AtenderExpediente = "AtenderExpediente";
    public const string ReasignarExpediente = "ReasignarExpediente";
    public const string FirmarEmisionSimulada = "FirmarEmisionSimulada";
    public const string AutorizarDevolucionSat = "AutorizarDevolucionSat";
    public const string EjecutarDevolucionSat = "EjecutarDevolucionSat";
    public const string SupervisarPlazos = "SupervisarPlazos";
    public const string GestionarPersonal = "GestionarPersonal";
    public const string DelegarPermisos = "DelegarPermisos";
    public const string ConsultarPanelAdministrativo = "ConsultarPanelAdministrativo";
    public const string ConsultarFinanzas = "ConsultarFinanzas";
    public const string ConsultarIncidencias = "ConsultarIncidencias";
    public const string ConsultarAuditoria = "ConsultarAuditoria";
    public const string TipoPermiso = "Permiso";

    public static IServiceCollection AddPortalAccess(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<PortalAccount>();
        services.AddScoped<IAuthorizationHandler>(provider => new PortalPolicyHandler(provider.GetRequiredService<PortalAccount>()));
        services.AddScoped<IAssignedExpedientes, UnavailableAssignments>();
        return services.AddAuthorization(options =>
        {
            foreach (var name in new[] { Ciudadano, Trabajador, Firmante, Administrador, CatalogoLectura, CatalogoEscritura, CatalogoAptitud, Reportes, CajaSatPago,
                AtenderExpediente, ReasignarExpediente, FirmarEmisionSimulada, AutorizarDevolucionSat, EjecutarDevolucionSat, SupervisarPlazos,
                GestionarPersonal, DelegarPermisos, ConsultarPanelAdministrativo, ConsultarFinanzas, ConsultarIncidencias, ConsultarAuditoria })
                options.AddPolicy(name, policy => policy.RequireAuthenticatedUser().AddRequirements(new PortalPermission(name)));
        });
    }

    private sealed record PortalPermission(string Name) : IAuthorizationRequirement;

    private sealed class PortalPolicyHandler(PortalAccount account) : AuthorizationHandler<PortalPermission>
    {
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PortalPermission requirement)
        {
            var user = await account.GetUserAsync();
            if (user is null)
                return;

            var profile = context.User.FindFirstValue(CitizenIdentity.ProfileClaim);
            if (requirement.Name == Ciudadano
                ? profile != CitizenIdentity.CitizenProfile || !CitizenIdentity.CanUseCitizenAccount(user)
                : profile != CitizenIdentity.InstitutionalProfile)
                return;

            var roles = await account.GetRolesAsync(user);
            if (requirement.Name is AtenderExpediente or ReasignarExpediente or FirmarEmisionSimulada or AutorizarDevolucionSat or SupervisarPlazos or
                GestionarPersonal or DelegarPermisos or ConsultarPanelAdministrativo or ConsultarFinanzas or ConsultarIncidencias or ConsultarAuditoria)
            {
                var role = requirement.Name switch { AtenderExpediente => Trabajador, FirmarEmisionSimulada => Firmante, _ => Administrador };
                if (roles.Contains(role, StringComparer.Ordinal) &&
                    (await account.GetClaimsAsync(user)).Any(claim => claim.Type == TipoPermiso && claim.Value == requirement.Name))
                    context.Succeed(requirement);
                return;
            }
            if (requirement.Name is CajaSatPago or EjecutarDevolucionSat)
            {
                if (roles.Contains(ApplicationRoles.CajeroSat, StringComparer.Ordinal) &&
                    (await account.GetClaimsAsync(user)).Any(claim => claim.Type == TipoPermiso && claim.Value == requirement.Name))
                    context.Succeed(requirement);
                return;
            }
            if (requirement.Name == Reportes)
            {
                if (roles.Contains(Trabajador, StringComparer.Ordinal) || roles.Contains(Administrador, StringComparer.Ordinal))
                    context.Succeed(requirement);
                return;
            }

            if (requirement.Name is not (CatalogoLectura or CatalogoEscritura or CatalogoAptitud))
            {
                if (roles.Contains(requirement.Name, StringComparer.Ordinal))
                    context.Succeed(requirement);
                return;
            }

            if (!roles.Contains(Trabajador, StringComparer.Ordinal))
                return;

            var claims = await account.GetClaimsAsync(user);
            if (claims.Any(claim => claim.Type == TipoPermiso &&
                (claim.Value == requirement.Name || requirement.Name == CatalogoLectura && claim.Value == CatalogoEscritura)))
                context.Succeed(requirement);
        }
    }
}

public sealed class PortalClaimsFactory(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
    IOptions<IdentityOptions> options) : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        foreach (var claim in identity.FindAll(CitizenIdentity.ProfileClaim).ToArray())
            identity.RemoveClaim(claim);
        return identity;
    }
}

public sealed class PortalAccount(UserManager<ApplicationUser> users, IHttpContextAccessor http)
{
    private Task<ApplicationUser?>? userTask;
    private Task<IList<string>>? rolesTask;
    private Task<IList<System.Security.Claims.Claim>>? claimsTask;

    public Task<ApplicationUser?> GetUserAsync() => userTask ??= ResolveAsync();

    public Task<IList<string>> GetRolesAsync(ApplicationUser user) => rolesTask ??= users.GetRolesAsync(user);

    public Task<IList<System.Security.Claims.Claim>> GetClaimsAsync(ApplicationUser user) =>
        claimsTask ??= users.GetClaimsAsync(user);

    public async Task<string?> GetLegacyCitizenKeyAsync()
    {
        var user = await GetUserAsync();
        if (user?.Dni is not { Length: 8 } dni || !dni.All(char.IsAsciiDigit))
            return null;

        // Registration collects a DNI but does not establish ownership of legacy records.
        var identifiers = (await GetClaimsAsync(user)).Where(claim => claim.Type == "Dni").ToArray();
        return identifiers.Length == 1 && identifiers[0].Value == dni ? dni : null;
    }

    private async Task<ApplicationUser?> ResolveAsync()
    {
        var principal = http.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
            return null;

        var account = await users.GetUserAsync(principal);
        return account is not null && !account.MunicipalDeshabilitado && !account.ActivacionMunicipalPendiente &&
            !await users.IsLockedOutAsync(account) ? account : null;
    }
}

public interface IAssignedExpedientes
{
    Task<IReadOnlyCollection<Guid>> GetActiveAsync(string workerId, CancellationToken cancellationToken);
}

// The legacy schema has no durable source of assignments.
internal sealed class UnavailableAssignments : IAssignedExpedientes
{
    public Task<IReadOnlyCollection<Guid>> GetActiveAsync(string workerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<Guid>>([]);
}
