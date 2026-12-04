using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DevolucionesController(DevolucionesSat service, PortalAccount cuenta, ConstanciasFinancieras constancias,
    ImposibilidadEmision imposibilidad) : Controller
{
    [HttpGet, Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Estado(Guid id, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user || !await service.EsPropioAsync(user.Id, id, ct)) return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, id);
        return View(new EstadoDevolucionesViewModel(await service.PropiasAsync(user.Id, id, ct),
            (await constancias.ConstanciasPropiasAsync(user.Id, id, ct)).ToHashSet()));
    }

    [HttpGet, Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Orden(Guid id, CancellationToken ct)
    {
        if (await PropiaAsync(id, ct) is not { } orden) return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, orden.Caso.ExpedienteId);
        return View(orden);
    }

    [HttpGet, Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Constancia(Guid id, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user || await constancias.DevolucionAsync(user.Id, id, ct) is not { } datos)
            return NotFound();
        var bytes = ConstanciasFinancieras.Crear(datos);
        PortalAuditMiddleware.SetExpediente(HttpContext, datos.ExpedienteId);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSTANCIA_DEVOLUCION_DESCARGADA");
        return File(bytes, "application/pdf", "constancia-devolucion.pdf");
    }

    [HttpPost, Authorize(Policy = PortalPolicies.AtenderExpediente), ValidateAntiForgeryToken]
    public async Task<IActionResult> Proponer(Guid id, Guid revision, MotivoDevolucionSat? categoria, string? evidencia, CancellationToken ct)
    {
        if (!ModelState.IsValid || await cuenta.GetUserAsync() is not { } user) return BadRequest();
        var result = await imposibilidad.ProponerAsync(user.Id, id, revision, categoria, evidencia, Correlacion, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, result == OriginalResult.Success ? ResultadoAuditoria.Pendiente : ResultadoAuditoria.Rechazo,
            result == OriginalResult.Success ? "IMPOSIBILIDAD_PROPUESTA" : "PROPUESTA_NO_ADMITIDA");
        return result switch
        {
            OriginalResult.Success => RedirectToAction("Detalle", "Atencion", new { id }),
            OriginalResult.Invalid => BadRequest(),
            OriginalResult.Conflict => Conflict(),
            _ => NotFound()
        };
    }

    [HttpGet, Authorize(Policy = PortalPolicies.ResolverImposibilidadEmision)]
    public async Task<IActionResult> Imposibilidades(CancellationToken ct) =>
        await cuenta.GetUserAsync() is { } user ? View(await imposibilidad.PendientesAsync(user.Id, ct)) : NotFound();

    [HttpPost, Authorize(Policy = PortalPolicies.ResolverImposibilidadEmision), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolverImposibilidad(Guid id, bool? confirmar, string? justificacion, CancellationToken ct)
    {
        if (!ModelState.IsValid || confirmar is null || await cuenta.GetUserAsync() is not { } user) return BadRequest();
        var result = await imposibilidad.ResolverAsync(user.Id, id, confirmar.Value, justificacion, Correlacion, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext,
            result == OriginalResult.Success && confirmar == true ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo,
            result != OriginalResult.Success ? "DECISION_NO_ADMITIDA" : confirmar.Value ? "IMPOSIBILIDAD_CONFIRMADA" : "IMPOSIBILIDAD_DENEGADA");
        if (result == OriginalResult.Success)
            TempData["ResultadoOperacion"] = confirmar.Value
                ? "Se confirmó la imposibilidad de emisión."
                : "Se registró la decisión de no confirmar la imposibilidad de emisión.";
        return result switch
        {
            OriginalResult.Success => RedirectToAction(nameof(Imposibilidades)),
            OriginalResult.Invalid => BadRequest(),
            OriginalResult.Conflict => Conflict("La preparación o el estado cambió. Comprueba el expediente antes de resolver."),
            _ => NotFound()
        };
    }

    [HttpGet, Authorize(Policy = PortalPolicies.AutorizarDevolucionSat)]
    public async Task<IActionResult> Administracion(CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user) return NotFound();
        return View(new BandejaDevoluciones(await service.AdministracionAsync(user.Id, ct), await service.TardiosAsync(user.Id, ct)));
    }

    [HttpGet, Authorize(Policy = PortalPolicies.AutorizarDevolucionSat)]
    public async Task<IActionResult> Revision(Guid id, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user || await service.RevisionAsync(user.Id, id, ct) is not { } caso) return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, caso.Caso.ExpedienteId);
        return View(caso);
    }

    [HttpPost, Authorize(Policy = PortalPolicies.AutorizarDevolucionSat), ValidateAntiForgeryToken]
    public async Task<IActionResult> Conciliar(Guid id, Guid cobro, MotivoDevolucionSat? categoria, string? motivo, string? evidencia, Guid clave, CancellationToken ct)
    {
        if (!ModelState.IsValid || await cuenta.GetUserAsync() is not { } user) return BadRequest();
        var result = await service.EvaluarAsync(user.Id, id, cobro, motivo, evidencia, clave, Correlacion, ct, categoria);
        return Resultado(result, () => RedirectToAction(nameof(Revision), new { id = result.Id }));
    }

    [HttpPost, Authorize(Policy = PortalPolicies.AutorizarDevolucionSat), ValidateAntiForgeryToken]
    public async Task<IActionResult> Gestionar(Guid id, Guid revision, string accion, string? motivo, string? evidencia, Guid clave, CancellationToken ct)
    {
        if (!ModelState.IsValid || await cuenta.GetUserAsync() is not { } user) return BadRequest();
        var result = await service.GestionarAsync(user.Id, id, revision, accion, motivo, evidencia, clave, Correlacion, ct);
        return Resultado(result, () => RedirectToAction(nameof(Revision), new { id }));
    }

    [HttpGet, Authorize(Policy = PortalPolicies.EjecutarDevolucionSat)]
    public async Task<IActionResult> Caja(string? referencia, CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user) return NotFound();
        var orden = referencia is null ? null : await service.CajaAsync(user.Id, referencia, ct);
        if (orden is not null) PortalAuditMiddleware.SetExpediente(HttpContext, orden.Caso.ExpedienteId);
        if (referencia is not null && orden is null) PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "ORDEN_NO_DISPONIBLE");
        return View(orden);
    }

    [HttpGet, Authorize(Policy = PortalPolicies.EjecutarDevolucionSat)]
    public async Task<IActionResult> Bandeja(CancellationToken ct)
    {
        if (await cuenta.GetUserAsync() is not { } user) return NotFound();
        return View(await service.BandejaVirtualAsync(user.Id, ct));
    }

    [HttpPost, Authorize(Policy = PortalPolicies.EjecutarDevolucionSat), ValidateAntiForgeryToken]
    public async Task<IActionResult> EjecutarVirtual(Guid id, Guid clave, CancellationToken ct)
    {
        if (!ModelState.IsValid || await cuenta.GetUserAsync() is not { } user) return BadRequest();
        var result = await service.EjecutarVirtualAsync(user.Id, id, clave, Correlacion, ct);
        return Resultado(result, () => RedirectToAction(nameof(Bandeja)));
    }

    [HttpPost, Authorize(Policy = PortalPolicies.EjecutarDevolucionSat), ValidateAntiForgeryToken]
    public async Task<IActionResult> Ejecutar(string? referencia, string? dniBeneficiario, Guid clave, CancellationToken ct)
    {
        if (!ModelState.IsValid || await cuenta.GetUserAsync() is not { } user) return BadRequest();
        var result = await service.EjecutarAsync(user.Id, referencia, dniBeneficiario, clave, Correlacion, ct);
        return Resultado(result, () => RedirectToAction(nameof(Caja)));
    }

    private Guid Correlacion => PortalAuditMiddleware.GetCorrelation(HttpContext);

    private async Task<OrdenDevolucion?> PropiaAsync(Guid id, CancellationToken ct) =>
        await cuenta.GetUserAsync() is { } user ? await service.OrdenPropiaAsync(user.Id, id, ct) : null;

    private IActionResult Resultado(ResultadoDevolucion result, Func<IActionResult> exito)
    {
        var outcome = result.Exito && result.Codigo != "Denegar" ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo;
        if (result.Codigo == "ALMACEN_NO_DISPONIBLE") outcome = ResultadoAuditoria.Error;
        PortalAuditMiddleware.SetOutcome(HttpContext, outcome, result.Codigo);
        if (result.ExpedienteId is { } id) PortalAuditMiddleware.SetExpediente(HttpContext, id);
        if (result.Exito)
        {
            if (result.Codigo == "RESERVADA")
                TempData["AdvertenciaOperacion"] = "La devolución sigue pendiente de confirmación. Consulta el caso antes de reintentar.";
            else
                TempData["ResultadoOperacion"] = result.Codigo switch
                {
                    "EVALUADA" => "Se registró el caso para evaluación de devolución.",
                    "Autorizar" => "Se autorizó la devolución.",
                    "Denegar" => "Se registró la denegación de la devolución.",
                    "Reevaluar" => "El caso volvió a evaluación con la nueva evidencia.",
                    "Reemitir" => "Se reemitió la orden de devolución.",
                    "COMPLETADA" => "La devolución simulada quedó completada.",
                    _ => "Se registró el resultado de la operación. Consulta el estado del caso."
                };
            return exito();
        }
        return result.Codigo switch
        {
            "RECURSO_NO_DISPONIBLE" => NotFound(),
            "DATOS_INVALIDOS" => BadRequest("Verifica los datos ingresados."),
            "ALMACEN_NO_DISPONIBLE" => StatusCode(503, "No se pudo confirmar la operación. Consulta el caso antes de reintentar."),
            _ => Conflict("La devolución no puede continuar con los datos o el estado actuales.")
        };
    }
}

public sealed record BandejaDevoluciones(List<CasoDevolucion> Casos, List<CobroPorConciliar> Tardios);
public sealed record EstadoDevolucionesViewModel(IReadOnlyList<CasoDevolucion> Casos, IReadOnlySet<Guid> Constancias);
