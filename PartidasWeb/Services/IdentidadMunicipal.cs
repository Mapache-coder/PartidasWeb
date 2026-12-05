using PartidasWeb.Data;

namespace PartidasWeb.Services;

public sealed record IdentidadMunicipal(string Id, string? NombreCompleto, string? Usuario)
{
    public string Etiqueta
    {
        get
        {
            if (string.IsNullOrWhiteSpace(NombreCompleto))
                return string.IsNullOrWhiteSpace(Usuario) ? "Cuenta municipal sin nombre de usuario" : Usuario;
            return string.IsNullOrWhiteSpace(Usuario) || NombreCompleto == Usuario
                ? NombreCompleto
                : $"{NombreCompleto} ({Usuario})";
        }
    }

    internal static IQueryable<ApplicationUser> Cuentas(IdentityDbContext db)
    {
        var rolesMunicipales = PersonalMunicipal.RolesMunicipales.ToArray();
        return db.Users.Where(u => u.Dni == null && (u.PersonalMunicipalGestionado || db.UserRoles.Any(ur => ur.UserId == u.Id &&
            db.Roles.Any(r => r.Id == ur.RoleId && rolesMunicipales.Contains(r.Name!)))) &&
            !db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == ApplicationRoles.Ciudadano)));
    }

    internal static IQueryable<IdentidadMunicipal> Etiquetas(IQueryable<ApplicationUser> cuentas) =>
        cuentas.Select(u => new IdentidadMunicipal(u.Id, u.NombreCompleto, u.UserName));
}
