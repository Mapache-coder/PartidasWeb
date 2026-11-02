using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly MvcWorkflowServices _workflows;

        public HomeController(ILogger<HomeController> logger, MvcWorkflowServices workflows)
        {
            _logger = logger;
            _workflows = workflows;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _workflows.GetDashboardAsync(User.IsInRole("OperadorMesaPartes") || User.IsInRole("Registrador") || User.IsInRole("Administrador"), cancellationToken));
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
