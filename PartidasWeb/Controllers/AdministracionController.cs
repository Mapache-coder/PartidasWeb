using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdministracionController(ConsultasAdministrativas consultas, TimeProvider clock) : Controller
{
    [HttpGet, Authorize(Policy = PortalPolicies.ConsultarPanelAdministrativo)]
    public async Task<IActionResult> Index(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, CancellationToken ct)
    {
        var filtro = Filtro(desde, hasta, tipo);
        return EsValido(filtro) ? View(new PanelAdmin(filtro, await consultas.IndicadoresAsync(filtro, ct))) : BadRequest();
    }

    [HttpGet, Authorize(Policy = PortalPolicies.SupervisarPlazos)]
    public async Task<IActionResult> Supervision(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, int pagina, CancellationToken ct)
    {
        var filtro = Filtro(desde, hasta, tipo);
        return EsValido(filtro) ? View(await consultas.SupervisionAsync(filtro, Limitar(pagina), ct)) : BadRequest();
    }

    [HttpGet, Authorize(Policy = PortalPolicies.ConsultarFinanzas)]
    public Task<IActionResult> Pagos(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, int pagina, CancellationToken ct) =>
        ConsultarAsync("Pagos simulados", Filtro(desde, hasta, tipo), pagina, consultas.PagosAsync, ct);

    [HttpGet, Authorize(Policy = PortalPolicies.ConsultarFinanzas)]
    public Task<IActionResult> Devoluciones(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, int pagina, CancellationToken ct) =>
        ConsultarAsync("Devoluciones simuladas", Filtro(desde, hasta, tipo), pagina, consultas.DevolucionesAsync, ct);

    [HttpGet, Authorize(Policy = PortalPolicies.ConsultarIncidencias)]
    public Task<IActionResult> Incidencias(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, int pagina, CancellationToken ct) =>
        ConsultarAsync("Incidencias de comunicaciones", Filtro(desde, hasta, tipo), pagina, consultas.IncidenciasAsync, ct);

    [HttpGet, Authorize(Policy = PortalPolicies.ConsultarAuditoria)]
    public async Task<IActionResult> Auditoria(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, int pagina, string? actor,
        string? accion, string? entidad, ResultadoAuditoria? resultado, CancellationToken ct)
    {
        var filtro = Filtro(desde, hasta, tipo);
        if (!EsValido(filtro) || actor?.Length > ConsultasAdministrativas.LongitudFiltroActor || accion?.Length > 80 || entidad?.Length > 120 ||
            resultado.HasValue && !Enum.IsDefined(resultado.Value)) return BadRequest();
        pagina = Limitar(pagina);
        var filas = await consultas.AuditoriaAsync(filtro, pagina, actor, accion, entidad, resultado, ct);
        return View("Consulta", new ConsultaAdmin("Bitácora de auditoría", filtro, pagina, filas, actor, accion, entidad, resultado));
    }

    private async Task<IActionResult> ConsultarAsync(string titulo, FiltroAdmin filtro, int pagina,
        Func<FiltroAdmin, int, CancellationToken, Task<List<FilaAdmin>>> buscar, CancellationToken ct) =>
        EsValido(filtro) ? View("Consulta", new ConsultaAdmin(titulo, filtro, Limitar(pagina), await buscar(filtro, Limitar(pagina), ct))) : BadRequest();

    private FiltroAdmin Filtro(DateOnly? desde, DateOnly? hasta, TipoActa? tipo) => FiltroAdmin.Crear(desde, hasta, tipo, clock.GetUtcNow());
    private bool EsValido(FiltroAdmin filtro) => ModelState.IsValid && filtro.Valido;
    private static int Limitar(int pagina) => Math.Clamp(pagina, 1, 10_000);
}
