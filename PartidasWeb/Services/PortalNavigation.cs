using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record PortalNavLink(string Label, string Controller, string Action, string Icon,
    string? Policy = null, bool Quick = false, string[]? RelatedActions = null, string? Bandeja = null)
{
    public string? Current(string? controller, string? action)
    {
        if (!string.Equals(Controller, controller, StringComparison.OrdinalIgnoreCase))
            return null;
        if (string.Equals(Action, action, StringComparison.OrdinalIgnoreCase))
            return "page";
        return RelatedActions?.Contains(action, StringComparer.OrdinalIgnoreCase) == true ? "location" : null;
    }
}

public sealed record PortalNavigationModel(LoginProfile? Profile, string? Name, string? UserId,
    IReadOnlyList<PortalNavLink> Links)
{
    public bool Municipal => Profile == LoginProfile.PersonalMunicipal;
    public bool Citizen => Profile == LoginProfile.Ciudadano;
}

public sealed class PortalNavigation(IAuthorizationService authorization, PortalAccount account, RegistryCatalogOptions catalog)
{
    private static readonly PortalNavLink Home = new("Inicio", "Home", "Index", "inicio");
    private static readonly PortalNavLink Consult = new("Consultar partida", "RegistroCivil", "Buscar", "buscar",
        Quick: true, RelatedActions: ["BusquedaAvanzada", "ConsultarPartida"]);
    private static readonly PortalNavLink Verify = new("Verificar documento", "MesaPartes", "Validar", "verificar", Quick: true);
    private static readonly PortalNavLink Request = new("Solicitar partida", "RegistroCivil", "BuscarAutenticada", "buscar",
        Quick: true, RelatedActions: ["SeleccionarActa", "Solicitar"]);
    private static readonly PortalNavLink Tracking = new("Mis trámites", "RegistroCivil", "Seguimiento", "expedientes", Quick: true);

    private static readonly PortalNavLink[] MunicipalLinks =
    [
        Home,
        new("Mesa de partes", "MesaPartes", "Bandeja", "expedientes", PortalPolicies.Trabajador, true,
            ["Revisar", "Observaciones", "Duplicidad"], "mesa"),
        new("Catálogo registral", "RegistroCivil", "Index", "catalogo", PortalPolicies.CatalogoLectura, true,
            ["Create", "Edit", "Details", "Importar", "Originales", "EvaluarOriginal", "CargarOriginal", "CambiarSuspension"]),
        new("Reportes asignados", "MesaPartes", "ReportesAsignados", "reportes", PortalPolicies.Trabajador),
        new("Atención pagada", "Atencion", "Bandeja", "atencion", PortalPolicies.AtenderExpediente, true,
            ["Detalle", "Disponibilidad", "Cargar", "Revisar", "Preparar", "Subsanar"], "atencion"),
        new("Pendientes de firma", "Certificacion", "Bandeja", "firma", PortalPolicies.FirmarEmisionSimulada, true,
            ["Firmar", "Original"], "firma"),
        new("Caja SAT simulada", "PagosSat", "Caja", "pagos", PortalPolicies.CajaSatPago, true,
            ["RecibirEvidencia", "Registrar"]),
        new("Devoluciones SAT", "Devoluciones", "Bandeja", "devoluciones", PortalPolicies.EjecutarDevolucionSat, true,
            ["Caja", "Ejecutar", "EjecutarVirtual"], "caja"),
        new("Panel administrativo", "Administracion", "Index", "reportes", PortalPolicies.ConsultarPanelAdministrativo, true),
        new("Personal y permisos", "Personal", "Index", "personal", PortalPolicies.GestionarPersonal, true,
            ["Editar", "Guardar", "EnviarAcceso"]),
        new("Supervisión de plazos", "Administracion", "Supervision", "supervision", PortalPolicies.SupervisarPlazos, true),
        new("Reasignación", "Atencion", "Supervision", "personal", PortalPolicies.ReasignarExpediente,
            RelatedActions: ["Reasignar"]),
        new("Evaluar devoluciones", "Devoluciones", "Administracion", "devoluciones", PortalPolicies.AutorizarDevolucionSat, true,
            ["Revision", "Conciliar", "Gestionar"], "devoluciones"),
        new("Evaluar imposibilidades", "Devoluciones", "Imposibilidades", "aviso", PortalPolicies.ResolverImposibilidadEmision, true,
            ["ResolverImposibilidad"], "imposibilidades"),
        new("Consulta de pagos", "Administracion", "Pagos", "pagos", PortalPolicies.ConsultarFinanzas),
        new("Consulta de devoluciones", "Administracion", "Devoluciones", "devoluciones", PortalPolicies.ConsultarFinanzas),
        new("Incidencias", "Administracion", "Incidencias", "aviso", PortalPolicies.ConsultarIncidencias),
        new("Bitácora", "Administracion", "Auditoria", "catalogo", PortalPolicies.ConsultarAuditoria)
    ];

    private Task<PortalNavigationModel>? navigation;

    public Task<PortalNavigationModel> ForAsync(ClaimsPrincipal user) => navigation ??= BuildAsync(user);

    private async Task<PortalNavigationModel> BuildAsync(ClaimsPrincipal user)
    {
        var profile = user.FindFirstValue(CitizenIdentity.ProfileClaim);
        var current = await account.GetUserAsync();
        if (current is not null && profile == CitizenIdentity.InstitutionalProfile)
        {
            var links = new List<PortalNavLink>();
            var checks = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var link in MunicipalLinks)
            {
                if (link.Policy is null)
                {
                    links.Add(link);
                    continue;
                }
                if (!checks.TryGetValue(link.Policy, out var allowed))
                    checks[link.Policy] = allowed = (await authorization.AuthorizeAsync(user, link.Policy)).Succeeded;
                if (allowed)
                    links.Add(link);
            }
            return new(LoginProfile.PersonalMunicipal, current.NombreCompleto, current.Id, links);
        }

        if (current is not null && profile == CitizenIdentity.CitizenProfile &&
            (await authorization.AuthorizeAsync(user, PortalPolicies.Ciudadano)).Succeeded)
            return new(LoginProfile.Ciudadano, current.NombreCompleto, current.Id,
                catalog.FictionalCitizenSearch ? [Home, Request, Tracking, Verify] : [Home, Tracking, Verify]);

        return new(null, null, null, [Home, Consult, Verify]);
    }
}
