using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class DestinatariosHitos(IdentityDbContext identity, TimeProvider clock)
{
    internal IQueryable<string> Personal(string rol, string permiso)
    {
        var ahora = clock.GetUtcNow();
        return from user in identity.Users
            join assigned in identity.UserRoles on user.Id equals assigned.UserId
            join role in identity.Roles on assigned.RoleId equals role.Id
            where role.Name == rol && !user.MunicipalDeshabilitado && !user.ActivacionMunicipalPendiente &&
                (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= ahora) &&
                identity.UserClaims.Any(c => c.UserId == user.Id && c.ClaimType == PortalPolicies.TipoPermiso && c.ClaimValue == permiso)
            select user.Id;
    }

    internal static IQueryable<AtencionPagada> TrabajoVigente(AuditoriaDbContext db) => db.AtencionesPagadas.Where(x =>
        x.TrabajadorId != null && ((x.Estado == EstadoAtencionPagada.Asignada &&
        x.Solicitud.Expediente.Estado == EstadoExpediente.EnRevision) || x.Solicitud.Expediente.Estado == EstadoExpediente.Subsanacion));

    internal static IQueryable<EmisionSimulada> FirmaVigente(AuditoriaDbContext db) => db.EmisionesSimuladas.Where(x =>
        x.Atencion.Solicitud.Expediente.Estado == EstadoExpediente.Preparacion && x.RevisionPreparacion == x.Atencion.Revision &&
        x.Estado != EstadoEmisionSimulada.Invalidada && x.Estado != EstadoEmisionSimulada.Publicada);
}
