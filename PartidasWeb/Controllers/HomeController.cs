using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly MvcWorkflowServices _workflows;
        private readonly IAuthorizationService _authorization;
        private readonly PortalNavigation _navigation;
        private readonly SolicitudesCiudadanas _solicitudes;

        public HomeController(ILogger<HomeController> logger, MvcWorkflowServices workflows, IAuthorizationService authorization,
            PortalNavigation navigation, SolicitudesCiudadanas solicitudes)
        {
            _logger = logger;
            _workflows = workflows;
            _authorization = authorization;
            _navigation = navigation;
            _solicitudes = solicitudes;
        }

        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index([FromServices] IAssignedExpedientes assignments,
            [FromServices] AtencionPagadaService atencion, [FromServices] CertificacionSimulada certificacion,
            [FromServices] DevolucionesSat devoluciones, CancellationToken cancellationToken)
        {
            var nav = await _navigation.ForAsync(User);
            if (nav.Citizen && nav.UserId is { } owner)
                return View(new HomeDashboardViewModel
                {
                    CuposDisponibles = await _solicitudes.CuposDisponiblesAsync(owner, cancellationToken),
                    SolicitudesRecientes = await _solicitudes.ConsultarAsync(owner, null, cancellationToken, limite: 3)
                });

            if (!nav.Municipal || nav.UserId is not { } actor)
                return View(new HomeDashboardViewModel());

            var isWorker = (await _authorization.AuthorizeAsync(User, PortalPolicies.Trabajador)).Succeeded;
            var canReadReports = (await _authorization.AuthorizeAsync(User, PortalPolicies.ConsultarPanelAdministrativo)).Succeeded;
            var dashboard = await _workflows.GetDashboardAsync(isWorker, canReadReports, cancellationToken);
            var indicadores = dashboard.IndicadoresMunicipales;
            if (isWorker)
            {
                var asignados = await assignments.GetActiveAsync(actor, cancellationToken);
                indicadores.Add(new("Expedientes asignados en Mesa de Partes",
                    (await _workflows.ContarMesaPartesAsync(asignados, cancellationToken)).ToString()));
            }
            if (nav.Links.Any(link => link.Policy == PortalPolicies.AtenderExpediente))
                indicadores.Add(new("Atención pagada asignada", (await atencion.ContarBandejaAsync(actor, cancellationToken)).ToString()));
            if (nav.Links.Any(link => link.Policy == PortalPolicies.FirmarEmisionSimulada))
                indicadores.Add(new("Pendientes de firma asignadas", (await certificacion.ContarBandejaAsync(actor, cancellationToken)).ToString()));
            if (nav.Links.Any(link => link.Policy == PortalPolicies.EjecutarDevolucionSat))
                indicadores.Add(new("Devoluciones virtuales por atender",
                    (await devoluciones.ContarBandejaVirtualAsync(actor, cancellationToken)).ToString()));
            return View(dashboard);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
