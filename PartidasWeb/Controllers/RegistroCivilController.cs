using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;

namespace PartidasWeb.Controllers;

[Authorize]
public sealed class RegistroCivilController(MvcWorkflowServices workflows, PortalAccount account,
    IAuthorizationService authorization, RegistryOriginals originals, SolicitudesCiudadanas solicitudes,
    CatalogoRegistral catalogo, RegistryCatalogOptions catalogoOptions, IDataProtectionProvider protection) : Controller
{
    private const string CookieConsulta = "MiPartida.ConsultaPendiente";
    private static readonly TimeSpan VigenciaConsulta = TimeSpan.FromMinutes(10);
    private sealed record CriteriosConsulta(TipoActa Tipo, string Dni);
    private sealed record SeleccionActa(string Ciudadano, Guid Sesion, Guid Acta, Guid Clave, byte[] Version);

    private ITimeLimitedDataProtector ProteccionConsulta() =>
        protection.CreateProtector("RegistroCivil.ConsultaPendiente.v2").ToTimeLimitedDataProtector();

    private ITimeLimitedDataProtector ProteccionContinuacion() =>
        protection.CreateProtector("RegistroCivil.ContinuacionPublica.v1").ToTimeLimitedDataProtector();

    private CookieOptions OpcionesConsulta() => new()
    {
        Path = Url.Action(nameof(BuscarAutenticada)),
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax
    };

    private IDataProtector ProteccionSeleccion(bool confirmar) =>
        protection.CreateProtector(confirmar ? "RegistroCivil.Confirmacion.v1" : "RegistroCivil.Coincidencia.v1");

    private async Task<Guid?> SesionCiudadanaAsync() =>
        CitizenSessionStore.ReadId((await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme)).Properties);

    private async Task<SeleccionActa?> LeerSeleccionAsync(string? comprobante, bool confirmar)
    {
        if (!catalogoOptions.FictionalCitizenSearch || comprobante is not { Length: > 0 and <= 4096 } ||
            await account.GetUserAsync() is not { } ciudadano || await SesionCiudadanaAsync() is not { } sesion)
            return null;

        try
        {
            var seleccion = JsonSerializer.Deserialize<SeleccionActa>(ProteccionSeleccion(confirmar).Unprotect(comprobante));
            return seleccion?.Ciudadano == ciudadano.Id && seleccion.Sesion == sesion ? seleccion : null;
        }
        catch (CryptographicException) { return null; }
        catch (JsonException) { return null; }
    }

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Buscar()
    {
        if (ConsultaConDatosEnUrl())
            return RechazarDatosDeBusquedaEnUrl();
        return View(new InicioConsultaPartidaViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RegistryCatalogRegistration.PublicQuery)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ConsultarPartida([FromForm] InicioConsultaPartidaViewModel model, CancellationToken ct)
    {
        if (!catalogoOptions.FictionalCitizenSearch)
            return NotFound();
        if (ConsultaConDatosEnUrl())
            return RechazarDatosDeBusquedaEnUrl();
        if (!FormularioDeConsultaValido(["__RequestVerificationToken", "Tipo", "Dni", "DesdeInicio"]) ||
            !ModelState.IsValid || model.Tipo is not { } tipo || !Enum.IsDefined(tipo) || !CatalogoRegistral.DniValido(model.Dni))
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CRITERIO_REGISTRAL_INVALIDO");
            ModelState.Clear();
            ModelState.AddModelError(string.Empty, "Selecciona el tipo de partida e ingresa un DNI de ocho dígitos.");
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return MostrarConsultaRapida(new InicioConsultaPartidaViewModel
            {
                Tipo = model.Tipo is { } anterior && Enum.IsDefined(anterior) ? anterior : null,
                Dni = CatalogoRegistral.DniValido(model.Dni) ? model.Dni : null,
                DesdeInicio = model.DesdeInicio
            });
        }

        var criterios = new CriteriosConsulta(tipo, model.Dni!);
        var elegible = await catalogo.ConsultarRapidaAsync(tipo, criterios.Dni, ct);
        ModelState.Clear();
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSULTA_RAPIDA");
        return MostrarConsultaRapida(new InicioConsultaPartidaViewModel
        {
            Tipo = tipo,
            DesdeInicio = model.DesdeInicio,
            Encontrada = elegible.HasValue,
            Continuacion = elegible == true
                ? ProteccionContinuacion().Protect(JsonSerializer.Serialize(criterios), VigenciaConsulta) : null
        });
    }

    private IActionResult MostrarConsultaRapida(InicioConsultaPartidaViewModel model)
    {
        if (!model.DesdeInicio || User.Identity?.IsAuthenticated == true) return View(nameof(Buscar), model);
        ViewData["ConsultaRapida"] = model;
        return View("~/Views/Home/Index.cshtml", new HomeDashboardViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> IniciarSolicitud([FromForm] string? continuacion)
    {
        if (!catalogoOptions.FictionalCitizenSearch) return NotFound();
        if (ConsultaConDatosEnUrl()) return RechazarDatosDeBusquedaEnUrl();
        if (!FormularioDeConsultaValido(["__RequestVerificationToken", "continuacion"]) ||
            LeerCriterios(continuacion, ProteccionContinuacion()) is not { } criterios)
            return BadRequest("La consulta ya no está disponible. Realiza una nueva consulta.");

        var opciones = OpcionesConsulta();
        opciones.MaxAge = VigenciaConsulta;
        Response.Cookies.Append(CookieConsulta, ProteccionConsulta().Protect(JsonSerializer.Serialize(criterios), VigenciaConsulta), opciones);
        var destino = Url.Action(nameof(BuscarAutenticada));
        return (await authorization.AuthorizeAsync(User, PortalPolicies.Ciudadano)).Succeeded
            ? RedirectToAction(nameof(BuscarAutenticada))
            : RedirectToAction(nameof(CuentaController.Login), "Cuenta", new { profile = LoginProfile.Ciudadano, returnUrl = destino });
    }

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult BusquedaAvanzada()
    {
        if (ConsultaConDatosEnUrl())
            return RechazarDatosDeBusquedaEnUrl();
        return View(new ActaSearchViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RegistryCatalogRegistration.PublicQuery)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Buscar([FromForm] ActaSearchViewModel model, CancellationToken cancellationToken)
    {
        if (ConsultaConDatosEnUrl())
            return RechazarDatosDeBusquedaEnUrl();

        string[] permitidos = ["__RequestVerificationToken", "TipoActa", "NumeroActa", "Criterio", "Anio"];
        if (!FormularioDeConsultaValido(permitidos) ||
            !ModelState.IsValid || model.TipoActa is not { } tipo || !Enum.IsDefined(tipo) ||
            !Enum.IsDefined(model.Criterio))
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CRITERIO_REGISTRAL_INVALIDO");
            ModelState.Clear();
            ModelState.AddModelError(string.Empty, "Selecciona el tipo de partida e ingresa el número de acta y un año válido.");
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(nameof(BusquedaAvanzada), new ActaSearchViewModel());
        }
        model.Resultado = await workflows.ConsultarActaPublicaAsync(model, cancellationToken);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSULTA_INDICE");
        return View(nameof(BusquedaAvanzada), model);
    }

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Solicitar() => MostrarBusquedaCiudadana();

    [HttpGet]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult BuscarAutenticada() => MostrarBusquedaCiudadana();

    private IActionResult MostrarBusquedaCiudadana()
    {
        if (!catalogoOptions.FictionalCitizenSearch)
            return NotFound();
        return ConsultaConDatosEnUrl() ? RechazarDatosDeBusquedaEnUrl() : View(nameof(BuscarAutenticada), LeerConsultaPendiente());
    }

    private BusquedaRegistral LeerConsultaPendiente()
    {
        if (!Request.Cookies.TryGetValue(CookieConsulta, out var protegida))
            return new();
        Response.Cookies.Delete(CookieConsulta, OpcionesConsulta());
        var consulta = LeerCriterios(protegida, ProteccionConsulta());
        return new() { Tipo = consulta?.Tipo, Dni = consulta?.Dni };
    }

    private static CriteriosConsulta? LeerCriterios(string? token, ITimeLimitedDataProtector protector)
    {
        if (token is not { Length: > 0 and <= 4096 }) return null;
        try
        {
            var consulta = JsonSerializer.Deserialize<CriteriosConsulta>(protector.Unprotect(token));
            return consulta is not null && Enum.IsDefined(consulta.Tipo) && CatalogoRegistral.DniValido(consulta.Dni) ? consulta : null;
        }
        catch (CryptographicException) { return null; }
        catch (JsonException) { return null; }
    }

    private bool FormularioDeConsultaValido(string[] permitidos) =>
        Request.HasFormContentType && Request.Form.All(x =>
            x.Value.Count == 1 && permitidos.Contains(x.Key, StringComparer.OrdinalIgnoreCase));

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> BuscarAutenticada([FromForm] BusquedaRegistral model, [FromServices] LimitesConsultaRegistral limites, CancellationToken ct)
    {
        if (!catalogoOptions.FictionalCitizenSearch || await account.GetUserAsync() is not { } owner ||
            await SesionCiudadanaAsync() is not { } sesion)
            return NotFound();
        model.Dni = model.Dni?.Trim();
        if (!limites.Permitir(owner.Id, RegistryCatalogRegistration.IpKey(HttpContext), true))
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "LIMITE_CONSULTA_REGISTRAL");
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }
        if (ConsultaConDatosEnUrl())
            return RechazarDatosDeBusquedaEnUrl();

        string[] criteriosAnteriores = ["Numero", "AnioRegistral", "NumeroActa", "Anio"];
        var formularioValido = Request.HasFormContentType && !criteriosAnteriores.Any(Request.Form.ContainsKey);
        var tipoValido = model.Tipo is { } tipo && Enum.IsDefined(tipo);
        var dniValido = CatalogoRegistral.DniValido(model.Dni);
        var anioValido = model.AnioHecho is >= 1 and <= 9999;
        if (!formularioValido || !ModelState.IsValid || !tipoValido || !dniValido || !anioValido)
        {
            PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CRITERIO_REGISTRAL_INVALIDO");
            ModelState.Clear();
            Response.StatusCode = StatusCodes.Status400BadRequest;
            if (!formularioValido)
            {
                ModelState.AddModelError(string.Empty, "Selecciona el tipo de partida e ingresa el DNI y el año del hecho.");
                return View(new BusquedaRegistral());
            }
            if (!tipoValido) ModelState.AddModelError(nameof(model.Tipo), "Selecciona un tipo de partida.");
            if (!dniValido) ModelState.AddModelError(nameof(model.Dni), "Ingresa un DNI de ocho dígitos.");
            if (!anioValido) ModelState.AddModelError(nameof(model.AnioHecho), "Ingresa un año válido entre 1 y 9999.");
            return View(new BusquedaRegistral
            {
                Tipo = tipoValido ? model.Tipo : null,
                Dni = dniValido ? model.Dni : null,
                AnioHecho = anioValido ? model.AnioHecho : null
            });
        }
        var protector = ProteccionSeleccion(false);
        model.Resultados = (await catalogo.BuscarAsync(model, ct)).Select(a => a with
        {
            Seleccion = protector.Protect(JsonSerializer.Serialize(new SeleccionActa(owner.Id, sesion, a.Id, Guid.NewGuid(), a.Version)))
        }).ToList();
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "CONSULTA_REGISTRAL_AUTORIZADA");
        return View(model);
    }

    private bool ConsultaConDatosEnUrl() => Request.QueryString.HasValue || RouteData.Values["id"] is not null;

    private IActionResult RechazarDatosDeBusquedaEnUrl()
    {
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Rechazo, "CRITERIO_REGISTRAL_INVALIDO");
        return BadRequest("Envía los criterios de búsqueda en el formulario.");
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SeleccionarActa(string? seleccion, CancellationToken ct)
    {
        if (await LeerSeleccionAsync(seleccion, false) is not { } autorizada ||
            await catalogo.SeleccionarAsync(autorizada.Acta, ct) is not { } acta ||
            !acta.Version.SequenceEqual(autorizada.Version))
            return SolicitudRechazada("SELECCION_INVALIDA", new(), 404);
        PortalAuditMiddleware.SetActa(HttpContext, acta.Id);
        PortalAuditMiddleware.SetOutcome(HttpContext, ResultadoAuditoria.Exito, "ACTA_SELECCIONADA");
        var confirmacion = ProteccionSeleccion(true).Protect(JsonSerializer.Serialize(autorizada));
        return View(nameof(Solicitar), new FormularioSolicitudViewModel(acta, autorizada.Clave, confirmacion));
    }

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult PrepararSolicitud() => SolicitudRechazada("SELECCION_INVALIDA", new(), 404);

    [HttpPost]
    [Authorize(Policy = PortalPolicies.Ciudadano)]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Solicitar(ConfirmarSolicitudViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid || model.ActaId == Guid.Empty || model.Clave == Guid.Empty || !model.Confirmada)
            return SolicitudRechazada("CONFIRMACION_INVALIDA", new(), 400);
        if (await LeerSeleccionAsync(model.Seleccion, true) is not { } autorizada ||
            autorizada.Acta != model.ActaId || autorizada.Clave != model.Clave)
            return SolicitudRechazada("SELECCION_INVALIDA", new(), 404);

        var result = await solicitudes.CrearAsync(autorizada.Ciudadano, autorizada.Acta, autorizada.Clave, model.Confirmada, ct,
            PortalAuditMiddleware.GetCorrelation(HttpContext), autorizada.Version);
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
        return SolicitudRechazada(result.Codigo, new(), status);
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
            results = results.Where(x => x.Coincide(filtro, ahora)).ToList();
        return View(new SeguimientoSolicitudViewModel(results.OrderByDescending(x => x.FechaActualizacionUtc).ToList(),
            historial, filtro, await solicitudes.CuposDisponiblesAsync(owner.Id, cancellationToken), ahora, id.HasValue,
            catalogoOptions.FictionalCitizenSearch));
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(TipoActa? tipoActa, bool? originalVigente, bool? suspendida,
        string? cursor, bool fragmento, CancellationToken cancellationToken, string? numeroActa = null, short? anioInscripcion = null)
    {
        numeroActa = string.IsNullOrWhiteSpace(numeroActa) ? null : numeroActa.Trim();
        if (!ModelState.IsValid || tipoActa.HasValue && !Enum.IsDefined(tipoActa.Value) ||
            numeroActa is { Length: > 40 } || anioInscripcion is < 1 or > 9999)
            return BadRequest("Los filtros no son válidos.");
        var protector = protection.CreateProtector("RegistroCivil.PaginaCatalogo.v1");
        CatalogoCursor? posicion = null;
        if (cursor is not null)
        {
            try
            {
                if (cursor.Length <= 4096)
                    posicion = JsonSerializer.Deserialize<CatalogoCursor>(protector.Unprotect(cursor));
            }
            catch (CryptographicException) { }
            catch (JsonException) { }
            if (posicion is null || posicion.TipoActa != tipoActa || posicion.OriginalVigente != originalVigente ||
                posicion.Suspendida != suspendida || posicion.NumeroActa != numeroActa || posicion.AnioInscripcion != anioInscripcion)
                return BadRequest("La página ya no corresponde a los filtros. Aplica los filtros nuevamente.");
        }

        var items = await workflows.GetActasAsync(tipoActa, originalVigente, suspendida, posicion, cancellationToken, numeroActa, anioInscripcion);
        string? siguiente = null;
        if (items.Count > MvcWorkflowServices.TamanoPaginaCatalogo)
        {
            items.RemoveAt(items.Count - 1);
            var ultima = items[^1];
            siguiente = protector.Protect(JsonSerializer.Serialize(new CatalogoCursor(tipoActa, originalVigente, suspendida,
                ultima.FechaRegistroUtc, ultima.ActaRegistralId, numeroActa, anioInscripcion)));
        }
        var model = new ActaListViewModel
        {
            TipoActa = tipoActa,
            OriginalVigente = originalVigente,
            Suspendida = suspendida,
            NumeroActa = numeroActa,
            AnioInscripcion = anioInscripcion,
            Siguiente = siguiente,
            CanEdit = (await authorization.AuthorizeAsync(User, PortalPolicies.CatalogoEscritura)).Succeeded,
            Items = items
        };
        return fragmento ? PartialView("_PaginaCatalogo", model) : View(model);
    }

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
            TempData["ResultadoOperacion"] = "El acta quedó registrada.";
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
        TempData["ResultadoOperacion"] = "Se guardó la corrección del acta.";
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
        TempData["ResultadoOperacion"] = suspender ? "El acta está suspendida." : "El acta está habilitada.";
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
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken), "El original quedó cargado para evaluación.");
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
        var mensaje = decision.Value switch
        {
            OriginalDecision.VerificarApto => "La versión quedó verificada como apta.",
            OriginalDecision.VerificarNoApto => "La versión quedó verificada como no apta.",
            _ => "Se registró la observación de la versión."
        };
        return OriginalResponse(id, await originals.ReviewAsync(id, originalId, revision, decision.Value, motivo,
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken), mensaje);
    }

    private IActionResult OriginalResponse(Guid acta, OriginalResult result, string? mensaje = null)
    {
        if (result == OriginalResult.Success)
        {
            if (mensaje is not null)
                TempData["ResultadoOperacion"] = mensaje;
            return RedirectToAction(nameof(Originales), new { id = acta });
        }
        PortalAuditMiddleware.SetOutcome(HttpContext,
            result == OriginalResult.Unavailable ? ResultadoAuditoria.Error : ResultadoAuditoria.Rechazo,
            result == OriginalResult.Conflict ? "ORIGINAL_CONFLICTO" : "ORIGINAL_NO_DISPONIBLE");
        return result switch
        {
            OriginalResult.Missing => NotFound(),
            OriginalResult.Invalid => BadRequest("Revisa el archivo o los datos de la operación."),
            OriginalResult.Conflict => Conflict("La versión cambió. Abre el catálogo nuevamente."),
            _ => StatusCode(StatusCodes.Status503ServiceUnavailable, "El original no está disponible. Consulta el estado antes de reintentar.")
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
            "SELECCION_INVALIDA" => "Vuelve a buscar el acta por DNI y año del hecho antes de confirmar.",
            "CUPO_AGOTADO" => "Ya tienes tres solicitudes activas.",
            "SOLICITUD_ACTIVA_DUPLICADA" => "Ya tienes una solicitud activa para esta acta.",
            "CLAVE_EN_USO" => "Vuelve a buscar el acta para confirmar una nueva solicitud.",
            _ => "Revisa los datos y confirma la solicitud."
        });
        return View(nameof(Solicitar), model);
    }
}
