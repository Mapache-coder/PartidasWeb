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

        public HomeController(ILogger<HomeController> logger, MvcWorkflowServices workflows, IAuthorizationService authorization)
        {
            _logger = logger;
            _workflows = workflows;
            _authorization = authorization;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var isWorker = (await _authorization.AuthorizeAsync(User, PortalPolicies.Trabajador)).Succeeded;
            var canReadReports = (await _authorization.AuthorizeAsync(User, PortalPolicies.ConsultarPanelAdministrativo)).Succeeded;
            return View(await _workflows.GetDashboardAsync(isWorker, canReadReports, cancellationToken));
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
