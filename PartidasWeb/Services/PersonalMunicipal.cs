using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class CambioPersonal
{
    public string? Id { get; set; }
    public string? Revision { get; set; }
    [Required, StringLength(256)] public string Usuario { get; set; } = "";
    [Required, StringLength(200)] public string Nombre { get; set; } = "";
    [Required, EmailAddress, StringLength(256)] public string Correo { get; set; } = "";
    public string[] Roles { get; set; } = [];
    public string[] Permisos { get; set; } = [];
    public string[] Delegables { get; set; } = [];
    public bool Habilitado { get; set; } = true;
    [Required, StringLength(500)] public string Motivo { get; set; } = "";
}

public sealed record PersonalFila(string Id, string Usuario, string Nombre, bool Habilitado, bool Pendiente);
public sealed record AccesoMunicipal(string Destino, string Token);
public sealed record ResultadoPersonal(string Codigo, string? Id = null, AccesoMunicipal? Acceso = null)
{
    public bool Exito => Id is not null;
}

public sealed class PersonalMunicipal(IdentityDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
    TimeProvider clock)
{
    private const string TipoDelegacion = "DelegacionMunicipal";
    private static readonly Dictionary<string, string[]> Capacidades = new(StringComparer.Ordinal)
    {
        [ApplicationRoles.OperadorMesaPartes] = [PortalPolicies.AtenderExpediente, PortalPolicies.CatalogoLectura, PortalPolicies.CatalogoEscritura, PortalPolicies.CatalogoAptitud],
        [ApplicationRoles.Registrador] = [PortalPolicies.FirmarEmisionSimulada],
        [ApplicationRoles.CajeroSat] = [PortalPolicies.CajaSatPago, PortalPolicies.EjecutarDevolucionSat],
        [ApplicationRoles.Administrador] = [PortalPolicies.GestionarPersonal, PortalPolicies.DelegarPermisos, PortalPolicies.ConsultarPanelAdministrativo,
            PortalPolicies.ConsultarFinanzas, PortalPolicies.ConsultarIncidencias, PortalPolicies.ConsultarAuditoria,
            PortalPolicies.ReasignarExpediente, PortalPolicies.SupervisarPlazos, PortalPolicies.AutorizarDevolucionSat,
            PortalPolicies.ResolverImposibilidadEmision]
    };

    public static IReadOnlyCollection<string> RolesMunicipales => Capacidades.Keys;
    public static IEnumerable<string> PermisosMunicipales => Capacidades.Values.SelectMany(x => x);
    public static string CapacidadesPredefinidas(string rol) =>
        string.Join(" ", Capacidades[rol].Where(permiso => permiso != PortalPolicies.DelegarPermisos));

    public async Task<List<PersonalFila>> ListarAsync(string actor, int pagina, CancellationToken ct) =>
        await PuedeGestionarAsync(actor) ? await Municipales().OrderBy(x => x.NormalizedUserName).ThenBy(x => x.Id)
            .Skip((Math.Clamp(pagina, 1, 10_000) - 1) * 25).Take(26)
            .Select(x => new PersonalFila(x.Id, x.UserName!, x.NombreCompleto ?? "", !x.MunicipalDeshabilitado, x.ActivacionMunicipalPendiente))
            .ToListAsync(ct) : [];

    public async Task<CambioPersonal?> ConsultarAsync(string actor, string id, CancellationToken ct)
    {
        if (!await PuedeGestionarAsync(actor) || await Municipales().SingleOrDefaultAsync(x => x.Id == id, ct) is not { } cuenta) return null;
        if (!await PuedeAdministrarDestinoAsync(actor, cuenta)) return null;
        return new() { Id = id, Revision = cuenta.ConcurrencyStamp, Usuario = cuenta.UserName!, Nombre = cuenta.NombreCompleto ?? "",
            Correo = cuenta.Email ?? "", Habilitado = !cuenta.MunicipalDeshabilitado, Roles = (await users.GetRolesAsync(cuenta)).ToArray(),
            Permisos = (await users.GetClaimsAsync(cuenta)).Where(c => c.Type == PortalPolicies.TipoPermiso).Select(c => c.Value).ToArray(),
            Delegables = (await users.GetClaimsAsync(cuenta)).Where(c => c.Type == TipoDelegacion).Select(c => c.Value).ToArray() };
    }

    public async Task<ResultadoPersonal> CambiarAsync(string actor, CambioPersonal cambio, Guid correlacion, CancellationToken ct)
    {
        var motivo = cambio.Motivo.Trim();
        if (!db.Database.IsRelational() || motivo.Length is < 1 or > 500 || !Validator.TryValidateObject(cambio, new(cambio), null, true) ||
            correlacion == Guid.Empty || string.Equals(actor, cambio.Id, StringComparison.OrdinalIgnoreCase)) return new("CAMBIO_NO_PERMITIDO");
        var nuevosRoles = cambio.Roles.Distinct(StringComparer.Ordinal).ToArray();
        var nuevosPermisos = cambio.Permisos.Distinct(StringComparer.Ordinal).ToArray();
        var nuevaDelegacion = cambio.Delegables.Distinct(StringComparer.Ordinal).ToArray();
        if (nuevosRoles.Any(r => !Capacidades.ContainsKey(r)) || nuevosPermisos.Except(nuevosRoles.SelectMany(r => Capacidades[r])).Any() ||
            nuevaDelegacion.Except(PermisosMunicipales).Any() || nuevaDelegacion.Length > 0 && !nuevosPermisos.Contains(PortalPolicies.DelegarPermisos))
            return new("ALCANCE_INVALIDO");
        await using var tx = await BloquearAsync(ct);
        if (!await PuedeGestionarAsync(actor)) return new("ACCESO_DENEGADO");
        var cuenta = cambio.Id is null ? null : await Municipales().SingleOrDefaultAsync(x => x.Id == cambio.Id, ct);
        if (cambio.Id is not null && cuenta is null) return new("RECURSO_NO_DISPONIBLE");
        if (cuenta is not null && cuenta.ConcurrencyStamp != cambio.Revision) return new("REVISION_OBSOLETA");
        if (cuenta is not null && !await PuedeAdministrarDestinoAsync(actor, cuenta)) return new("ALCANCE_INVALIDO");
        var anteriores = cuenta is null ? [] : (await users.GetRolesAsync(cuenta)).ToArray();
        if (anteriores.Any(rol => !Capacidades.ContainsKey(rol))) return new("ALCANCE_INVALIDO");
        var claims = cuenta is null ? [] : (await users.GetClaimsAsync(cuenta)).Where(c => c.Type is PortalPolicies.TipoPermiso or TipoDelegacion).ToArray();
        var permisosAnteriores = claims.Where(c => c.Type == PortalPolicies.TipoPermiso).Select(c => c.Value).ToArray();
        var delegacionAnterior = claims.Where(c => c.Type == TipoDelegacion).Select(c => c.Value).ToArray();
        var autoridad = await AutorizadorAsync(actor);
        var correoNuevo = cambio.Correo.Trim();
        var cambiaCorreo = cuenta is not null && !string.Equals(cuenta.Email, correoNuevo, StringComparison.OrdinalIgnoreCase);
        var scope = nuevosPermisos.Except(permisosAnteriores).Concat(permisosAnteriores.Except(nuevosPermisos))
            .Concat(nuevaDelegacion.Except(delegacionAnterior)).Concat(delegacionAnterior.Except(nuevaDelegacion));
        var cambioAdmin = nuevosRoles.Contains(ApplicationRoles.Administrador) != anteriores.Contains(ApplicationRoles.Administrador);
        if ((scope.Any() || cambioAdmin || cambiaCorreo) && (autoridad is null || !autoridad.Contains(PortalPolicies.DelegarPermisos) || scope.Except(autoridad).Any()))
            return new("ALCANCE_INVALIDO");
        var esNueva = cuenta is null;
        var deshabilitada = cuenta?.MunicipalDeshabilitado;
        cuenta ??= new ApplicationUser { ActivacionMunicipalPendiente = true, LockoutEnabled = true };
        cuenta.UserName = cambio.Usuario.Trim();
        cuenta.NombreCompleto = cambio.Nombre.Trim();
        cuenta.Email = correoNuevo;
        cuenta.PersonalMunicipalGestionado = true;
        cuenta.MunicipalDeshabilitado = !cambio.Habilitado;
        if (cambiaCorreo)
        {
            cuenta.EmailConfirmed = false;
            cuenta.ActivacionMunicipalPendiente = true;
        }
        var guardado = esNueva ? await users.CreateAsync(cuenta) : await users.UpdateAsync(cuenta);
        if (!guardado.Succeeded || !await CambiarRolesAsync(cuenta, anteriores, nuevosRoles)) return new("DATOS_NO_VALIDOS");
        var retirar = claims.Where(c => !(c.Type == TipoDelegacion ? nuevaDelegacion : nuevosPermisos).Contains(c.Value)).ToArray();
        var agregar = nuevosPermisos.Except(permisosAnteriores).Select(p => new Claim(PortalPolicies.TipoPermiso, p))
            .Concat(nuevaDelegacion.Except(delegacionAnterior).Select(p => new Claim(TipoDelegacion, p))).ToArray();
        if (retirar.Length > 0 && !(await users.RemoveClaimsAsync(cuenta, retirar)).Succeeded ||
            agregar.Length > 0 && !(await users.AddClaimsAsync(cuenta, agregar)).Succeeded) return new("DATOS_NO_VALIDOS");
        if (!await HayAdministradorAsync(ct)) return new("ULTIMO_ADMINISTRADOR");
        if (!(await users.UpdateSecurityStampAsync(cuenta)).Succeeded) return new("REVISION_OBSOLETA");

        var acciones = new List<string> { esNueva ? "PERSONAL_ALTA" : "PERSONAL_EDICION" };
        if (deshabilitada.HasValue && deshabilitada != cuenta.MunicipalDeshabilitado)
            acciones.Add(cuenta.MunicipalDeshabilitado ? "PERSONAL_DESHABILITADO" : "PERSONAL_REACTIVADO");
        if (!anteriores.ToHashSet().SetEquals(nuevosRoles)) acciones.Add("ROLES_ACTUALIZADOS");
        if (!permisosAnteriores.ToHashSet().SetEquals(nuevosPermisos)) acciones.Add("PERMISOS_ACTUALIZADOS");
        if (!delegacionAnterior.ToHashSet().SetEquals(nuevaDelegacion)) acciones.Add("DELEGACION_ACTUALIZADA");
        await AuditarAsync(tx, actor, cuenta.Id, correlacion, motivo, ct, acciones);
        await tx.CommitAsync(ct);
        return new("PERSONAL_GUARDADO", cuenta.Id);
    }

    public async Task<ResultadoPersonal> SolicitarAccesoAsync(string actor, string id, string motivo, Guid correlacion, CancellationToken ct)
    {
        if (!db.Database.IsRelational() || motivo.Trim().Length is < 1 or > 500 || correlacion == Guid.Empty ||
            string.Equals(actor, id, StringComparison.OrdinalIgnoreCase)) return new("CAMBIO_NO_PERMITIDO");
        await using var tx = await BloquearAsync(ct);
        if (!await PuedeGestionarAsync(actor) || await Municipales().SingleOrDefaultAsync(x => x.Id == id, ct) is not { } cuenta ||
            cuenta.MunicipalDeshabilitado || cuenta.Email is null || !await PuedeAdministrarDestinoAsync(actor, cuenta))
            return new("RECURSO_NO_DISPONIBLE");
        if (!(await users.UpdateSecurityStampAsync(cuenta)).Succeeded) return new("REVISION_OBSOLETA");
        var token = await users.GeneratePasswordResetTokenAsync(cuenta);
        await AuditarAsync(tx, actor, id, correlacion, motivo, ct, ["ACCESO_MUNICIPAL_SOLICITADO"]);
        await tx.CommitAsync(ct);
        return new("ACCESO_MUNICIPAL_SOLICITADO", id, new(cuenta.Email, token));
    }

    public async Task<bool> CompletarAccesoAsync(string id, string token, string password, Guid correlacion, CancellationToken ct)
    {
        if (!db.Database.IsRelational() || string.IsNullOrWhiteSpace(id) || token.Length is < 1 or > 4096) return false;
        var previa = await Municipales().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (previa is null || previa.MunicipalDeshabilitado || !await users.VerifyUserTokenAsync(previa,
            users.Options.Tokens.PasswordResetTokenProvider, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token)) return false;
        await using var tx = await BloquearAsync(ct);
        var cuenta = await Municipales().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (cuenta is null || cuenta.MunicipalDeshabilitado || !(await users.ResetPasswordAsync(cuenta, token, password)).Succeeded) return false;
        cuenta.EmailConfirmed = true;
        cuenta.ActivacionMunicipalPendiente = false;
        cuenta.LockoutEnd = null;
        cuenta.AccessFailedCount = 0;
        if (!(await users.UpdateAsync(cuenta)).Succeeded) return false;
        await AuditarAsync(tx, id, id, correlacion, "Confirmación por enlace de acceso municipal", ct, ["ACCESO_MUNICIPAL_CONFIRMADO"]);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> AprovisionarAsync(string usuario, string correo, string password, CancellationToken ct)
    {
        if (!db.Database.IsRelational() || string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(correo) ||
            !new EmailAddressAttribute().IsValid(correo)) return false;
        await using var tx = await BloquearAsync(ct);
        if (await HayAdministradorAsync(ct) || await users.FindByNameAsync(usuario) is not null) return false;
        var cuenta = new ApplicationUser { UserName = usuario, Email = correo, NombreCompleto = usuario, EmailConfirmed = true,
            PersonalMunicipalGestionado = true, LockoutEnabled = true };
        if (!(await users.CreateAsync(cuenta, password)).Succeeded || !await CambiarRolesAsync(cuenta, [], [ApplicationRoles.Administrador])) return false;
        // The trusted host operator establishes the initial scope. Every later grant is constrained by it.
        var permisos = Capacidades[ApplicationRoles.Administrador].Select(p => new Claim(PortalPolicies.TipoPermiso, p))
            .Concat(PermisosMunicipales.Select(p => new Claim(TipoDelegacion, p)));
        if (!(await users.AddClaimsAsync(cuenta, permisos)).Succeeded) return false;
        await AuditarAsync(tx, null, cuenta.Id, Guid.NewGuid(), "Aprovisionamiento inicial", ct, ["PERSONAL_APROVISIONADO"]);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> RecuperarAdministradorAsync(string usuario, string correo, string password, CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return false;
        await using var tx = await BloquearAsync(ct);
        var cuenta = await users.FindByNameAsync(usuario);
        if (cuenta is null || !string.Equals(cuenta.Email, correo, StringComparison.OrdinalIgnoreCase) || cuenta.MunicipalDeshabilitado ||
            cuenta.ActivacionMunicipalPendiente || !await users.IsInRoleAsync(cuenta, ApplicationRoles.Administrador)) return false;
        var permisos = await users.GetClaimsAsync(cuenta);
        if (!permisos.Any(c => c.Type == PortalPolicies.TipoPermiso && c.Value == PortalPolicies.GestionarPersonal)) return false;
        var token = await users.GeneratePasswordResetTokenAsync(cuenta);
        if (!(await users.ResetPasswordAsync(cuenta, token, password)).Succeeded) return false;
        cuenta.LockoutEnd = null;
        cuenta.AccessFailedCount = 0;
        if (!(await users.UpdateAsync(cuenta)).Succeeded) return false;
        await AuditarAsync(tx, null, cuenta.Id, Guid.NewGuid(), "Recuperación administrativa desde terminal autorizada", ct, ["ADMIN_RECUPERADO_LOCALMENTE"]);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> HabilitarDelegacionImposibilidadAsync(string usuario, string correo, string password, CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return false;
        await using var tx = await BloquearAsync(ct);
        var cuenta = await users.FindByNameAsync(usuario);
        if (cuenta is null || !string.Equals(cuenta.Email, correo, StringComparison.OrdinalIgnoreCase) ||
            await AutorizadorAsync(cuenta.Id) is not { } alcance || !alcance.Contains(PortalPolicies.DelegarPermisos) ||
            !await users.CheckPasswordAsync(cuenta, password))
            return false;
        var claims = await users.GetClaimsAsync(cuenta);
        if (!claims.Any(c => c.Type == TipoDelegacion && c.Value == PortalPolicies.SupervisarPlazos) ||
            !claims.Any(c => c.Type == TipoDelegacion && c.Value == PortalPolicies.AutorizarDevolucionSat))
            return false;
        if (claims.Any(c => c.Type == TipoDelegacion && c.Value == PortalPolicies.ResolverImposibilidadEmision))
            return true;
        if (!(await users.AddClaimAsync(cuenta, new Claim(TipoDelegacion, PortalPolicies.ResolverImposibilidadEmision))).Succeeded)
            return false;
        await AuditarAsync(tx, null, cuenta.Id, Guid.NewGuid(), "Delegación inicial de imposibilidad desde terminal autorizada",
            ct, ["DELEGACION_ACTUALIZADA"]);
        await tx.CommitAsync(ct);
        return true;
    }

    private IQueryable<ApplicationUser> Municipales()
    {
        var rolesMunicipales = Capacidades.Keys.ToArray();
        return db.Users.Where(u => u.Dni == null && (u.PersonalMunicipalGestionado || db.UserRoles.Any(ur => ur.UserId == u.Id &&
            db.Roles.Any(r => r.Id == ur.RoleId && rolesMunicipales.Contains(r.Name!)))) &&
            !db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == ApplicationRoles.Ciudadano)));
    }

    private async Task<HashSet<string>?> AutorizadorAsync(string id)
    {
        var actor = await users.FindByIdAsync(id);
        if (actor is null || actor.MunicipalDeshabilitado || actor.ActivacionMunicipalPendiente || await users.IsLockedOutAsync(actor) ||
            !await users.IsInRoleAsync(actor, ApplicationRoles.Administrador)) return null;
        var claims = await users.GetClaimsAsync(actor);
        if (!claims.Any(c => c.Type == PortalPolicies.TipoPermiso && c.Value == PortalPolicies.GestionarPersonal)) return null;
        return claims.Where(c => c.Type == PortalPolicies.TipoPermiso || c.Type == TipoDelegacion &&
            c.Value is not (PortalPolicies.GestionarPersonal or PortalPolicies.DelegarPermisos)).Select(c => c.Value).ToHashSet(StringComparer.Ordinal);
    }

    private async Task<bool> PuedeGestionarAsync(string id) => (await AutorizadorAsync(id))?.Contains(PortalPolicies.GestionarPersonal) == true;

    private async Task<bool> PuedeAdministrarDestinoAsync(string actor, ApplicationUser destino)
    {
        var autoridad = await AutorizadorAsync(actor);
        var permisos = (await users.GetClaimsAsync(destino)).Where(c => c.Type is PortalPolicies.TipoPermiso or TipoDelegacion).Select(c => c.Value);
        return autoridad is not null && (autoridad.Contains(PortalPolicies.DelegarPermisos) && !permisos.Except(autoridad).Any() ||
            !permisos.Any() && !await users.IsInRoleAsync(destino, ApplicationRoles.Administrador));
    }

    private Task<bool> HayAdministradorAsync(CancellationToken ct) => db.Users.AnyAsync(u => !u.MunicipalDeshabilitado &&
        !u.ActivacionMunicipalPendiente && db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == ApplicationRoles.Administrador)) &&
        db.UserClaims.Any(c => c.UserId == u.Id && c.ClaimType == PortalPolicies.TipoPermiso && c.ClaimValue == PortalPolicies.GestionarPersonal) &&
        db.UserClaims.Any(c => c.UserId == u.Id && c.ClaimType == PortalPolicies.TipoPermiso && c.ClaimValue == PortalPolicies.DelegarPermisos), ct);

    private async Task<bool> CambiarRolesAsync(ApplicationUser cuenta, string[] anteriores, string[] nuevos)
    {
        foreach (var rol in nuevos.Except(anteriores))
        {
            if (!await roles.RoleExistsAsync(rol) && !(await roles.CreateAsync(new IdentityRole(rol))).Succeeded) return false;
            if (!(await users.AddToRoleAsync(cuenta, rol)).Succeeded) return false;
        }
        var retirar = anteriores.Except(nuevos).ToArray();
        return retirar.Length == 0 || (await users.RemoveFromRolesAsync(cuenta, retirar)).Succeeded;
    }

    private async Task<IDbContextTransaction> BloquearAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'M08:PersonalMunicipal', @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51073, 'Bloqueo de administración no disponible.', 1;
                """, ct);
            return tx;
        }
        catch { await tx.DisposeAsync(); throw; }
    }

    private async Task AuditarAsync(IDbContextTransaction tx, string? actor, string destino, Guid correlacion, string motivo,
        CancellationToken ct, IEnumerable<string> acciones)
    {
        // Both contexts write against the same connection and transaction so a failed audit cancels the mutation.
        await using var auditoria = new AuditoriaDbContext(new DbContextOptionsBuilder<AuditoriaDbContext>()
            .UseSqlServer(db.Database.GetDbConnection()).Options);
        await auditoria.Database.UseTransactionAsync(tx.GetDbTransaction(), ct);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(motivo.Trim())));
        foreach (var accion in acciones)
            auditoria.AuditoriaLogs.Add(new() { ActorId = actor is null ? "M08" : PortalAuditMiddleware.PseudonimoActor(actor),
                Recurso = $"CuentaMunicipal:{PortalAuditMiddleware.PseudonimoActor(destino)}", Operacion = accion,
                DetalleHash = hash, CorrelationId = correlacion, Resultado = ResultadoAuditoria.Exito, FechaUtc = clock.GetUtcNow() });
        await auditoria.SaveChangesAsync(ct);
    }
}
