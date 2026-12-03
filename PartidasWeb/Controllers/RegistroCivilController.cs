using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
public sealed class RegistroCivilController(MvcWorkflowServices workflows, PortalAccount account,
    IAuthorizationService authorization, RegistryOriginals originals, SolicitudesCiudadanas solicitudes,
    CatalogoRegistral catalogo, RegistryCatalogOptions catalogoOptions) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Buscar()
    {
        ViewData["ConsultaPublica"] = true;
        return View(new ActaSearchViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RegistryCatalogRegistration.PublicQuery)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Buscar(ActaSearchViewModel model, CancellationToken cancellationToken)
    {
        ViewData["ConsultaPublica"] = true;
        model.Exists = null;
        if (ModelState.IsValid)
        {
            model.Exists = await workflows.FindActaAsync(model, cancellationToken);
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSULTA_INDICE");
        }
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Solicitar() => View(new FormularioSolicitudViewModel(new()));

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult BuscarAutenticada() => catalogoOptions.FictionalCitizenSearch ? View(new BusquedaRegistral()) : NotFound();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> BuscarAutenticada(BusquedaRegistral model, [FromServices] LimitesConsultaRegistral limites, CancellationToken ct)
    {
        if (!catalogoOptions.FictionalCitizenSearch || await account.GetUserAsync() is not { } owner)
            return NotFound();
        model.Dni = model.Dni?.Trim();
        model.Numero = model.Numero?.Trim();
        var porDni = !string.IsNullOrEmpty(model.Dni) || model.AnioHecho.HasValue;
        if (!limites.Permitir(owner.Id, RegistryCatalogRegistration.IpKey(HttpContext), porDni))
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "LIMITE_CONSULTA_REGISTRAL");
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }
        if (!ModelState.IsValid || model.Tipo is not { } tipo || !Enum.IsDefined(tipo) ||
            (porDni ? !CatalogoRegistral.DniValido(model.Dni) || model.AnioHecho is not (>= 1 and <= 9999) ||
                !string.IsNullOrEmpty(model.Numero) || model.AnioRegistral.HasValue
              : model.Numero is not { Length: > 0 and <= 40 } || model.AnioRegistral is not (>= 1 and <= 9999)))
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CRITERIO_REGISTRAL_INVALIDO");
            ModelState.AddModelError(string.Empty, "Selecciona el tipo y completa una sola búsqueda.");
            return View(model);
        }
        model.Resultados = await catalogo.BuscarAsync(model, ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSULTA_REGISTRAL_AUTORIZADA");
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SeleccionarActa(Guid id, CancellationToken ct)
    {
        if (!catalogoOptions.FictionalCitizenSearch || await catalogo.SeleccionarAsync(id, ct) is not { } acta)
            return NotFound();
        PortalAuditMiddleware.SetActa(HttpContext, id);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "ACTA_SELECCIONADA");
        return View(nameof(Solicitar), new FormularioSolicitudViewModel(new(), acta, Guid.NewGuid()));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PrepararSolicitud([Bind(Prefix = "Busqueda")] ActaSearchViewModel busqueda, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return SolicitudRechazada("CRITERIO_INVALIDO", new(busqueda), 400);

        var acta = await solicitudes.PrepararAsync(busqueda.TipoActa!.Value, busqueda.NumeroActa, busqueda.Anio, ct);
        if (acta is not null)
            PortalAuditMiddleware.SetActa(HttpContext, acta.Id);
        return acta is null ? SolicitudRechazada("ACTA_NO_ELEGIBLE", new(busqueda), 404)
            : View(nameof(Solicitar), new FormularioSolicitudViewModel(busqueda, acta, Guid.NewGuid()));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Solicitar(ConfirmarSolicitudViewModel model, CancellationToken ct)
    {
        if (await account.GetUserAsync() is not { } owner)
            return NotFound();
        if (!ModelState.IsValid)
            return SolicitudRechazada("CONFIRMACION_INVALIDA", new(new()), 400);

        var result = await solicitudes.CrearAsync(owner.Id, model.ActaId, model.Clave, model.Confirmada, ct,
            PortalAuditMiddleware.GetCorrelation(HttpContext));
        if (result.ExpedienteId is { } id)
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, result.Codigo);
            PortalAuditMiddleware.SetExpediente(HttpContext, id);
            PortalAuditMiddleware.SetActa(HttpContext, model.ActaId);
            return RedirectToAction(nameof(Seguimiento), new { id });
        }

        var status = result.Codigo switch
        {
            "CONFIRMACION_INVALIDA" => 400,
            "ACTA_NO_ELEGIBLE" => 404,
            _ => 409
        };
        return SolicitudRechazada(result.Codigo, new(new()), status);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Seguimiento(Guid? id, FiltroSeguimiento filtro, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(filtro) || await account.GetUserAsync() is not { } owner)
            return NotFound();

        var results = await solicitudes.ConsultarAsync(owner.Id, id, cancellationToken);
        IReadOnlyList<HitoSolicitudViewModel> historial = [];
        if (id is { } expediente && results.Count > 0)
            historial = await solicitudes.HistorialAsync(owner.Id, expediente, cancellationToken);
        if ((!id.HasValue || results.Count == 0) && await account.GetLegacyCitizenKeyAsync() is { } legacy)
            results.AddRange(await workflows.GetCitizenExpedientesAsync(legacy, id, cancellationToken));
        if (id is { } encontrado)
        {
            if (results.Count == 0)
                return NotFound();
            PortalAuditMiddleware.SetExpediente(HttpContext, encontrado);
        }
        var ahora = solicitudes.AhoraUtc;
        if (!id.HasValue)
            results = results.Where(x => filtro == FiltroSeguimiento.Vigentes
                ? x.Grupo(ahora) != FiltroSeguimiento.Archivadas : x.Grupo(ahora) == filtro).ToList();
        return View(new SeguimientoSolicitudViewModel(results.OrderByDescending(x => x.FechaActualizacionUtc).ToList(),
            historial, filtro, await solicitudes.CuposDisponiblesAsync(owner.Id, cancellationToken), ahora, id.HasValue));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> CancelarSolicitud(Guid id, Guid clave, Guid revision,
        [FromServices] PagosSatV2 pagos, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        if (await account.GetUserAsync() is not { } owner)
            return NotFound();
        var resultado = await pagos.CancelarPropiaAsync(owner.Id, id, clave, revision, PortalAuditMiddleware.GetCorrelation(HttpContext), ct);
        PortalAuditMiddleware.SetOutcome(HttpContext, resultado.Exito ? ResultadoAuditoria.Exito : ResultadoAuditoria.Rechazo, resultado.Codigo);
        if (!resultado.Exito)
            return resultado.Codigo switch
            {
                "RECURSO_NO_DISPONIBLE" => NotFound(),
                "CONFIRMACION_INVALIDA" => BadRequest(),
                "PAGO_NO_DESCARTADO" => Conflict("No se pudo acreditar la ausencia definitiva de pago. La solicitud conserva su estado."),
                _ => Conflict("La solicitud cambió. Abre nuevamente el trámite.")
            };
        PortalAuditMiddleware.SetExpediente(HttpContext, id);
        return RedirectToAction(nameof(Seguimiento), new { id });
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    public async Task<IActionResult> Subsanacion(Guid id, CancellationToken cancellationToken) =>
        await CanSubsanarAsync(id, cancellationToken)
            ? View(new SubsanacionViewModel { ExpedienteId = id })
            : NotFound();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subsanacion(SubsanacionViewModel model, CancellationToken cancellationToken)
    {
        if (!await CanSubsanarAsync(model.ExpedienteId, cancellationToken))
            return NotFound();
        if (!ModelState.IsValid)
            return View(model);

        return StatusCode(StatusCodes.Status503ServiceUnavailable, "El registro de subsanación todavía no está disponible.");
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [SinRenovacionCiudadana]
    public IActionResult Alertas() => RedirectToAction("Index", "Notificaciones");

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Descargar(Guid id, CancellationToken ct)
    {
        if (await account.GetUserAsync() is not { } user ||
            HttpContext.RequestServices.GetService<CertificacionSimulada>() is not { } service ||
            await service.DescargarAsync(user.Id, id, ct) is not { } documento)
            return NotFound();
        PortalAuditMiddleware.SetExpediente(HttpContext, id);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(documento, "application/pdf", "emision-simulada.pdf");
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    public async Task<IActionResult> Index(TipoActa? tipo, EstadoExpediente? estado, CancellationToken cancellationToken) =>
        View(new ActaListViewModel
        {
            TipoActa = tipo,
            Estado = estado,
            CanEdit = (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded,
            Items = await workflows.GetActasAsync(tipo, estado, cancellationToken)
        });

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    public IActionResult Create() => View(new ActaEditViewModel { Anio = (short)DateTime.UtcNow.Year });

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Importar() => View();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ImportacionCatalogo.LimiteHttp)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Importar(IFormFile? archivo, string? confirmacion,
        [FromServices] ImportacionCatalogo importacion, CancellationToken ct)
    {
        if (archivo is null || !ModelState.IsValid)
            return BadRequest();
        try
        {
            var resultado = await importacion.ProcesarAsync(archivo, OperacionCatalogo(), confirmacion, ct);
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, confirmacion is null ? "IMPORTACION_PREVIA" : "IMPORTACION_CONFIRMADA");
            return View(resultado);
        }
        catch (InvalidDataException e)
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "IMPORTACION_INVALIDA");
            ModelState.AddModelError(string.Empty, e.Message);
            return View();
        }
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    public IActionResult Plantilla(string formato) => ImportacionCatalogo.Plantilla(formato) is { } plantilla
        ? File(plantilla.Datos, plantilla.TipoContenido, "catalogo." + formato) : NotFound();

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ActaEditViewModel model, CancellationToken cancellationToken)
    {
        ValidarActa(model);
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var coincidence = await workflows.HasPotentialMatchAsync(model, cancellationToken);
            var acta = await workflows.CreateActaAsync(model, cancellationToken, OperacionCatalogo());
            PortalAuditMiddleware.CatalogoAuditado(HttpContext);
            SetCoincidenceWarning(coincidence);
            return RedirectToAction(nameof(Details), new { id = acta.ActaRegistralId });
        }
        catch (ActaDuplicadaException)
        {
            return DuplicateActa(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var acta = await workflows.GetActaDetailsAsync(id, true, cancellationToken);
        return acta is null ? NotFound() : View(acta);
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ActaEditViewModel model, CancellationToken cancellationToken)
    {
        ValidarActa(model);
        if (string.IsNullOrWhiteSpace(model.Motivo))
            ModelState.AddModelError(nameof(model.Motivo), "Indica el motivo de la corrección.");
        if (!ModelState.IsValid)
            return View(model);

        var expectedVersion = new byte[8];
        var coincidence = false;
        try
        {
            if (model.RowVersion is null ||
                !Convert.TryFromBase64String(model.RowVersion, expectedVersion, out var written) ||
                written != expectedVersion.Length)
                return StaleActa(model);

            coincidence = await workflows.HasPotentialMatchAsync(model, cancellationToken);
            if (!await workflows.UpdateActaAsync(model, expectedVersion, cancellationToken, OperacionCatalogo()))
            {
                return StaleActa(model);
            }
        }
        catch (ActaDuplicadaException)
        {
            return DuplicateActa(model);
        }

        SetCoincidenceWarning(coincidence);
        PortalAuditMiddleware.CatalogoAuditado(HttpContext);
        return RedirectToAction(nameof(Details), new { id = model.ActaRegistralId });
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var canEdit = (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded;
        var acta = await workflows.GetActaDetailsAsync(id, canEdit, cancellationToken);
        if (acta is { Suspendida: true })
            ViewData["RevisionRegistral"] = await catalogo.ExpedientesEnRevisionAsync(id, cancellationToken);
        return acta is null ? NotFound() : View(acta);
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarSuspension(Guid id, string? version, bool suspender, string? motivo, CancellationToken ct)
    {
        var esperada = new byte[8];
        if (!ModelState.IsValid || version is null || !Convert.TryFromBase64String(version, esperada, out var length) ||
            length != esperada.Length || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
            return BadRequest();
        if (!await catalogo.CambiarSuspensionAsync(id, esperada, suspender, motivo, OperacionCatalogo(), ct))
            return Conflict("La versión cambió. Abre nuevamente el acta.");
        PortalAuditMiddleware.CatalogoAuditado(HttpContext);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Originales(Guid id, CancellationToken cancellationToken)
    {
        if (!await originals.ExistsAsync(id, cancellationToken))
            return NotFound();
        return View(new RegistryOriginalsViewModel(id,
            (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded,
            (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoAptitud)).Succeeded,
            await originals.ListAsync(id, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoEscritura)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(PrivateRegistryFiles.UploadLimit + 65536)]
    public async Task<IActionResult> CargarOriginal(Guid id, IFormFile? archivo, string? origen, CancellationToken cancellationToken)
    {
        if (archivo is null || archivo.Length is <= 0 or > PrivateRegistryFiles.UploadLimit ||
            string.IsNullOrWhiteSpace(origen) || origen.Length > 100)
            return OriginalResponse(id, OriginalResult.Invalid);
        await using var stream = archivo.OpenReadStream();
        return OriginalResponse(id, await originals.UploadAsync(id, stream, origen,
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken));
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.CatalogoLectura)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> LeerOriginal(Guid id, Guid originalId, CancellationToken cancellationToken)
    {
        var original = await originals.DownloadAsync(id, originalId, cancellationToken);
        if (original.Content is null)
            return OriginalResponse(id, original.Result);
        PortalAuditMiddleware.SetActa(HttpContext, id);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(original.Content, "application/octet-stream", "original-registral.pdf");
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.CatalogoAptitud)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EvaluarOriginal(Guid id, Guid originalId, Guid revision, OriginalDecision? decision,
        string? motivo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || decision is null || motivo?.Length > 500)
            return OriginalResponse(id, OriginalResult.Invalid);
        return OriginalResponse(id, await originals.ReviewAsync(id, originalId, revision, decision.Value, motivo,
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken));
    }

    private IActionResult OriginalResponse(Guid acta, OriginalResult result)
    {
        if (result == OriginalResult.Success)
            return RedirectToAction(nameof(Originales), new { id = acta });
        PortalAuditMiddleware.SetOutcome(HttpContext,
            result == OriginalResult.Unavailable ? ResultadoAuditoria.Error : ResultadoAuditoria.Rechazo,
            result == OriginalResult.Conflict ? "ORIGINAL_CONFLICTO" : "ORIGINAL_NO_DISPONIBLE");
        return result switch
        {
            OriginalResult.Missing => NotFound(),
            OriginalResult.Invalid => BadRequest("Revisa el archivo o los datos de la operación."),
            OriginalResult.Conflict => Conflict("La versión cambió. Abre el catálogo nuevamente."),
            _ => StatusCode(StatusCodes.Status503ServiceUnavailable)
        };
    }

    private IActionResult StaleActa(ActaEditViewModel model)
    {
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CONFLICTO_CONCURRENCIA");
        Response.StatusCode = StatusCodes.Status409Conflict;
        ModelState.AddModelError(string.Empty, "No fue posible actualizar el acta. Vuelve a abrirla antes de intentar otro cambio.");
        return View(nameof(Edit), model);
    }

    private void SetCoincidenceWarning(bool coincidence)
    {
        if (coincidence)
            TempData["CoincidenciaRegistral"] = "Hay una coincidencia de titulares o DNI con otra clave. Revisa los datos registrados.";
    }

    private void ValidarActa(ActaEditViewModel model)
    {
        if (CatalogoRegistral.Validar(model) is { } error)
            ModelState.AddModelError(string.Empty, error);
    }

    private OperationContext OperacionCatalogo() =>
        new(PortalAuditMiddleware.GetCorrelation(HttpContext), User.FindFirstValue(ClaimTypes.NameIdentifier));

    private async Task<bool> CanSubsanarAsync(Guid id, CancellationToken cancellationToken) =>
        await account.GetLegacyCitizenKeyAsync() is { } owner &&
        await workflows.CanSubsanarAsync(id, owner, cancellationToken);

    private IActionResult DuplicateActa(ActaEditViewModel model)
    {
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "ACTA_DUPLICADA");
        Response.StatusCode = StatusCodes.Status409Conflict;
        ModelState.AddModelError(string.Empty, "Ya existe un acta con el mismo tipo, número y año. Revisa esos datos antes de guardar.");
        return View(model);
    }

    private IActionResult SolicitudRechazada(string codigo, FormularioSolicitudViewModel model, int status)
    {
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, codigo);
        Response.StatusCode = status;
        ModelState.AddModelError(string.Empty, codigo switch
        {
            "ACTA_NO_ELEGIBLE" => "No hay un acta disponible para solicitar con esos datos.",
            "CUPO_AGOTADO" => "Ya tienes tres solicitudes activas.",
            "SOLICITUD_ACTIVA_DUPLICADA" => "Ya tienes una solicitud activa para esta acta.",
            "CLAVE_EN_USO" => "Vuelve a buscar el acta para confirmar una nueva solicitud.",
            _ => "Revisa los datos y confirma la solicitud."
        });
        return View(nameof(Solicitar), model);
    }
}
