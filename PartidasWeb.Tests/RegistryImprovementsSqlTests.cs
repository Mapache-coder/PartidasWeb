using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Controllers;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task PublicRegistrySearchByEventYearUsesSqlAndKeepsResultsPrivate() =>
        WithDatabaseAsync(async (provider, _, _) =>
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            ActaRegistral Acta(string numero, short inscripcion, short? hecho, bool visible = true) => new()
            {
                TipoActa = TipoActa.Defuncion, NumeroActa = numero, Anio = inscripcion, AnioHecho = hecho,
                VisibleEnConsulta = visible, TitularPrincipal = "Titular privado ficticio", DniTitularPrincipal = "87770011"
            };
            var records = new[]
            {
                Acta("Clave-Á", 2021, 2020), Acta("CLAVE-Á", 2022, 2020),
                Acta("Clave-Á", 2023, 2019), Acta("Clave-Á", 2024, 2019, false),
                Acta("SOLO-RESTRINGIDA", 2025, 2020, false), Acta("HISTORICA", 1980, null)
            };
            db.ActasRegistrales.AddRange(records);
            await db.SaveChangesAsync(Ct);

            await using var portal = new SecurityWorkflowTests.Portal { LocalDbConnection = db.Database.GetConnectionString() };
            await portal.InitializeAsync();
            using var visitor = portal.Client();
            const string route = "/RegistroCivil/Buscar";
            var form = await visitor.GetStringAsync("/RegistroCivil/BusquedaAvanzada");
            Assert.DoesNotContain("name=\"Dni\"", form);
            Assert.DoesNotContain("Ingresa un año válido.</", form);
            Assert.DoesNotContain("Selecciona el tipo de partida e ingresa el número", form);
            var token = SecurityWorkflowTests.Portal.Token(form);
            const string found = "Existe una coincidencia en el índice público.";
            const string absent = "No hay una coincidencia visible.";
            var cases = new[]
            {
                ("  clave-á ", "1", "2020", "Selecciona «Año de inscripción»", "Año de fallecimiento"),
                ("clave-á", "1", "2019", found, "Año de fallecimiento"),
                ("clave-á", "0", "2022", found, "Año de inscripción"),
                ("clave-á", "1", "2025", absent, "Año de fallecimiento"),
                ("SOLO-RESTRINGIDA", "1", "2020", absent, "Año de fallecimiento"),
                ("HISTORICA", "1", "1980", absent, "Año de fallecimiento"),
                ("HISTORICA", "0", "1980", found, "Año de inscripción")
            };
            foreach (var (number, criterion, year, expected, label) in cases)
            {
                using var response = await SecurityWorkflowTests.Portal.PostAsync(visitor, route, new()
                {
                    ["__RequestVerificationToken"] = token, ["TipoActa"] = "2",
                    ["NumeroActa"] = number, ["Criterio"] = criterion, ["Anio"] = year
                });
                Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
                Assert.True(response.Headers.CacheControl?.NoStore);
                var html = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                Assert.Contains(expected, html);
                Assert.Contains(label, html);
                Assert.DoesNotContain("Titular privado ficticio", html);
                Assert.DoesNotContain("87770011", html);
                Assert.All(records, acta => Assert.DoesNotContain(acta.ActaRegistralId.ToString(), html));
            }

            var fields = new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token, ["TipoActa"] = "2", ["NumeroActa"] = "clave-á", ["Criterio"] = "1"
            };
            using var missingYear = await SecurityWorkflowTests.Portal.PostAsync(visitor, route, fields);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, missingYear.StatusCode);
            fields["Anio"] = "2020";
            foreach (var rejectedField in new[] { "Dni", "Nombre", "FechaNacimiento" })
            {
                using var rejected = await SecurityWorkflowTests.Portal.PostAsync(visitor, route, new(fields) { [rejectedField] = "87770011" });
                Assert.Equal(System.Net.HttpStatusCode.BadRequest, rejected.StatusCode);
                Assert.DoesNotContain("87770011", await rejected.Content.ReadAsStringAsync());
            }
            using var fullDate = await SecurityWorkflowTests.Portal.PostAsync(visitor, route, new(fields) { ["Anio"] = "2020-03-12" });
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, fullDate.StatusCode);
            using var query = await SecurityWorkflowTests.Portal.PostAsync(visitor, route + "?Dni=87770011", fields);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, query.StatusCode);
            var noToken = new Dictionary<string, string>(fields);
            noToken.Remove("__RequestVerificationToken");
            using var unprotected = await SecurityWorkflowTests.Portal.PostAsync(visitor, route, noToken);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, unprotected.StatusCode);
        });

    [LocalDbFact]
    public Task RegistryCatalogPagesInSqlWithIndependentFilters() => WithDatabaseAsync(async (provider, _, originales) =>
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var fecha = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var lote = Enumerable.Range(1, 53).Select(i => new ActaRegistral
        {
            NumeroActa = $"PAG-{i:D2}", Anio = 2026, TitularPrincipal = "Titular ficticio",
            TipoActa = TipoActa.Defuncion, FechaRegistroUtc = fecha, Suspendida = i % 2 == 0
        }).ToArray();
        lote[0].DocumentoFuenteRef = "referencia heredada";
        lote[0].DocumentoFuenteHash = new string('A', 64);
        lote[2].ExpedienteId = (await db.Expedientes.SingleAsync(Ct)).ExpedienteId;
        db.ActasRegistrales.AddRange(lote);
        db.OriginalesDigitales.AddRange(
            new OriginalDigital { ActaRegistralId = lote[0].ActaRegistralId, Estado = EstadoOriginal.Cargado,
                Referencia = Guid.NewGuid(), Version = 1, Hash = new string('B', 64) },
            new OriginalDigital { ActaRegistralId = lote[1].ActaRegistralId, Estado = EstadoOriginal.Verificado, Apto = false,
                Referencia = Guid.NewGuid(), Vigente = true, Version = 1, Hash = new string('C', 64) });
        await db.SaveChangesAsync(Ct);

        var workflows = new MvcWorkflowServices(db);
        var conOriginal = Assert.Single(await workflows.GetActasAsync(null, true, null, null, Ct));
        Assert.Equal(lote[1].ActaRegistralId, conOriginal.ActaRegistralId);
        Assert.True(conOriginal.Suspendida);
        Assert.Empty(await workflows.GetActasAsync(TipoActa.Defuncion, true, false, null, Ct));
        Assert.Single(await workflows.GetActasAsync(TipoActa.Defuncion, true, true, null, Ct));
        var porNumero = Assert.Single(await workflows.GetActasAsync(TipoActa.Defuncion, true, true, null, Ct, "pag-02", 2026));
        Assert.Equal(lote[1].ActaRegistralId, porNumero.ActaRegistralId);
        Assert.Empty(await workflows.GetActasAsync(TipoActa.Defuncion, true, true, null, Ct, "pag-02", 2025));
        Assert.All(await workflows.GetActasAsync(null, null, true, null, Ct), x => Assert.True(x.Suspendida));
        Assert.All(await workflows.GetActasAsync(TipoActa.Defuncion, false, false, null, Ct), x =>
        {
            Assert.False(x.OriginalVigente);
            Assert.False(x.Suspendida);
        });

        var ids = new List<Guid>();
        CatalogoCursor? cursor = null;
        foreach (var cantidad in new[] { 26, 26, 4 })
        {
            var pagina = await workflows.GetActasAsync(TipoActa.Defuncion, null, null, cursor, Ct);
            Assert.Equal(cantidad, pagina.Count);
            Assert.All(pagina, x => Assert.Equal(TipoActa.Defuncion, x.TipoActa));
            ids.AddRange(pagina.Take(25).Select(x => x.ActaRegistralId));
            var ultima = pagina.Take(25).Last();
            cursor = new(TipoActa.Defuncion, null, null, ultima.FechaRegistroUtc, ultima.ActaRegistralId);
        }
        Assert.Empty(await workflows.GetActasAsync(TipoActa.Defuncion, null, null, cursor, Ct));
        Assert.Equal(lote.Select(x => x.ActaRegistralId).Append(originales[2]).Order(), ids.Order());
    });

    [LocalDbFact]
    public Task RegistrySearchFindsBothSpousesAndRetainsSeparateHistoricalData() => WithDatabaseAsync(async (provider, _, acts) =>
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var workflows = scope.ServiceProvider.GetRequiredService<MvcWorkflowServices>();
        var catalogo = scope.ServiceProvider.GetRequiredService<CatalogoRegistral>();
        var legado = await db.ActasRegistrales.Include(x => x.Participantes).SingleAsync(x => x.ActaRegistralId == acts[0]);
        Assert.Null(legado.AnioHecho);
        Assert.Equal(legado.TitularPrincipal, Assert.Single(legado.Participantes).NombreHistorico);
        var secundarioHeredado = await db.ParticipantesRegistrales.SingleAsync(x => x.ActaRegistralId == acts[3] && x.Posicion == 2);
        Assert.Equal(RolParticipanteRegistral.Historico, secundarioHeredado.Rol);
        Assert.Equal("Dato secundario heredado", secundarioHeredado.NombreHistorico);
        var primer = await workflows.CreateActaAsync(Matrimonio("M-PRUEBA-1"));
        await workflows.CreateActaAsync(Matrimonio("M-PRUEBA-2"));
        var historico = Matrimonio("M-HISTORICA");
        historico.AnioHecho = null;
        historico.DniTitularSecundario = null;
        historico.DniTitularPrincipal = "09900014";
        await workflows.CreateActaAsync(historico);
        var noVisible = Matrimonio("M-NO-VISIBLE");
        noVisible.DniTitularPrincipal = "09900015";
        noVisible.VisibleEnConsulta = false;
        await workflows.CreateActaAsync(noVisible);

        foreach (var dni in new[] { "09900012", "09900013" })
        {
            Assert.Equal(true, await catalogo.ConsultarRapidaAsync(TipoActa.Matrimonio, dni, Ct));
            Assert.Equal(2, (await catalogo.BuscarAsync(new() { Tipo = TipoActa.Matrimonio, Dni = dni, AnioHecho = 2020 }, Ct)).Count);
            Assert.Empty(await catalogo.BuscarAsync(new() { Tipo = TipoActa.Matrimonio, Dni = dni, AnioHecho = 2023 }, Ct));
        }
        Assert.Equal(false, await catalogo.ConsultarRapidaAsync(TipoActa.Matrimonio, "09900014", Ct));
        Assert.Null(await catalogo.ConsultarRapidaAsync(TipoActa.Matrimonio, "09900015", Ct));
        Assert.Null(await catalogo.ConsultarRapidaAsync(TipoActa.Matrimonio, "09900099", Ct));
        Assert.Empty(await catalogo.BuscarAsync(new() { Tipo = TipoActa.Matrimonio }, Ct));
        Assert.Equal(ResultadoConsultaPublica.Coincidencia,
            await workflows.ConsultarActaPublicaAsync(new() { TipoActa = TipoActa.Matrimonio, NumeroActa = "M-HISTORICA", Anio = 2023 }));

        var modelo = Matrimonio("M-PRUEBA-1");
        modelo.ActaRegistralId = primer.ActaRegistralId;
        modelo.TitularPrincipal = "Nombre corregido";
        modelo.Motivo = "Dato ficticio verificado";
        Assert.True(await workflows.UpdateActaAsync(modelo, primer.RowVersion, Ct, OperacionCatalogoPrueba()));
        var revisiones = await db.ParticipantesRegistrales.AsNoTracking().Where(x => x.ActaRegistralId == primer.ActaRegistralId && x.Posicion == 1)
            .OrderBy(x => x.Revision).ToListAsync();
        Assert.Equal(new[] { "Contrayente ficticio A", "Nombre corregido" }, revisiones.Select(x => x.NombreHistorico));
        Assert.Single(revisiones.Select(x => x.PersonaRegistralId).Distinct());
        Assert.Equal(2, await db.ParticipantesRegistrales.Where(x => x.ActaRegistralId == primer.ActaRegistralId)
            .Select(x => x.PersonaRegistralId).Distinct().CountAsync());
        Assert.Contains(await db.AuditoriaLogs.ToListAsync(), x => x.CodigoError == "ACTA_CORREGIDA" && x.DetalleHash != null);
    }, administracion: true);

    [LocalDbFact]
    public Task RegistryOwnerProjectionAndRateLimitsRespectDemoPolicy() => WithDatabaseAsync(async (provider, _, _) =>
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var workflows = scope.ServiceProvider.GetRequiredService<MvcWorkflowServices>();
        var acta = await workflows.CreateActaAsync(Matrimonio("M-PROPIEDAD"));
        var solicitud = await CreateAsync(provider, "ciudadano-ficticio-tercero", acta.ActaRegistralId);
        Assert.True(solicitud.Exito);
        var servicio = scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
        Assert.Contains("Contrayente ficticio B", Assert.Single(await servicio.ConsultarAsync("ciudadano-ficticio-tercero", solicitud.ExpedienteId, Ct)).Titulares);
        Assert.Empty(await servicio.ConsultarAsync("ciudadano-ajeno", solicitud.ExpedienteId, Ct));
        var opciones = scope.ServiceProvider.GetRequiredService<RegistryCatalogOptions>();
        opciones.FictionalCitizenSearch = false;
        Assert.Null(Assert.Single(await servicio.ConsultarAsync("ciudadano-ficticio-tercero", solicitud.ExpedienteId, Ct)).Titulares);
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<CatalogoRegistral>()
            .BuscarAsync(new() { Tipo = TipoActa.Matrimonio, Dni = "09900013", AnioHecho = 2020 }, Ct));
        Assert.Equal(ResultadoConsultaPublica.Coincidencia,
            await workflows.ConsultarActaPublicaAsync(new() { TipoActa = TipoActa.Matrimonio, NumeroActa = "M-PROPIEDAD", Anio = 2023 }));

        using var minuto = new LimitesConsultaRegistral(new() { CitizenIpQueriesPerMinute = 200 });
        for (var i = 0; i < 10; i++)
            Assert.True(minuto.Permitir("cuenta", "127.0.0.1", true));
        Assert.False(minuto.Permitir("cuenta", "127.0.0.2", true));
        Assert.True(minuto.Permitir("otra-cuenta", "127.0.0.1", true));
        using var hora = new LimitesConsultaRegistral(new() { CitizenIpQueriesPerMinute = 200, CitizenQueriesPerMinute = 200 });
        for (var i = 0; i < 100; i++)
            Assert.True(hora.Permitir("cuenta", "127.0.0.1", true));
        Assert.False(hora.Permitir("cuenta", "127.0.0.2", true));
        using var origen = new LimitesConsultaRegistral(new() { CitizenIpQueriesPerMinute = 1 });
        Assert.True(origen.Permitir("cuenta", "127.0.0.1", false));
        Assert.False(origen.Permitir("otra-cuenta", "127.0.0.1", true));
        Assert.NotNull(await db.SolicitudesCiudadanas.FindAsync(solicitud.ExpedienteId));
    }, administracion: true);

    [LocalDbFact]
    public Task RegistryPortalPoliciesAndAuditUseLiveSqlAccountWithoutPersistingQueryCriteria() =>
        WithDatabaseAsync(async (provider, clock, _) =>
        {
            const string ciudadano = "solicitante-ficticio-catalogo";
            const string editor = "editor-ficticio-catalogo";
            await AddPersonAsync(provider, ciudadano, PortalPolicies.Ciudadano, null);
            await AddPersonAsync(provider, editor, PortalPolicies.Trabajador, PortalPolicies.CatalogoEscritura);
            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var cuenta = await identity.Users.SingleAsync(x => x.Id == ciudadano);
            cuenta.Dni = "09900012";
            cuenta.Email = "persona@example.test";
            cuenta.NormalizedEmail = "PERSONA@EXAMPLE.TEST";
            cuenta.SecurityStamp = Guid.NewGuid().ToString();
            cuenta.EmailConfirmed = true;
            cuenta.ReniecCheckedAt = clock.GetUtcNow();
            await identity.SaveChangesAsync();

            var httpAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            try
            {
                async Task<bool> Permitida(string actor, string perfil, string permiso)
                {
                    await using var request = provider.CreateAsyncScope();
                    var http = new DefaultHttpContext
                    {
                        RequestServices = request.ServiceProvider,
                        User = new ClaimsPrincipal(new ClaimsIdentity(
                            [new(ClaimTypes.NameIdentifier, actor), new(CitizenIdentity.ProfileClaim, perfil)], "Fixture"))
                    };
                    httpAccessor.HttpContext = http;
                    return (await request.ServiceProvider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(http.User, permiso)).Succeeded;
                }

                Assert.True(await Permitida(ciudadano, CitizenIdentity.CitizenProfile, PortalPolicies.Ciudadano));
                Assert.False(await Permitida(ciudadano, "sesion-parcial", PortalPolicies.Ciudadano));
                Assert.False(await Permitida(ciudadano, CitizenIdentity.CitizenProfile, PortalPolicies.CatalogoEscritura));
                Assert.True(await Permitida(editor, CitizenIdentity.InstitutionalProfile, PortalPolicies.CatalogoEscritura));
                await identity.UserClaims.Where(x => x.UserId == editor).ExecuteDeleteAsync();
                Assert.False(await Permitida(editor, CitizenIdentity.InstitutionalProfile, PortalPolicies.CatalogoEscritura));

                var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new(ClaimTypes.NameIdentifier, ciudadano)], "Fixture")) };
                context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new ControllerActionDescriptor
                {
                    ControllerName = "RegistroCivil", ActionName = nameof(RegistroCivilController.BuscarAutenticada)
                }), "Búsqueda registral"));
                context.Request.Path = "/RegistroCivil/BuscarAutenticada";
                context.Request.QueryString = new QueryString("?DNI=09900012");
                await new PortalAuditMiddleware(
                    http => { PortalAuditMiddleware.SetOutcome(http, ResultadoAuditoria.Exito, "CONSULTA_REGISTRAL_AUTORIZADA"); return Task.CompletedTask; },
                    provider.GetRequiredService<PortalAuditWriter>()).InvokeAsync(context);
                var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
                var evento = await db.AuditoriaLogs.SingleAsync(x => x.Operacion == "RegistroCivil.BuscarAutenticada");
                Assert.NotEqual(ciudadano, evento.ActorId);
                Assert.Equal(PortalAuditMiddleware.GetCorrelation(context), evento.CorrelationId);
                Assert.Equal("RegistroCivil", evento.Recurso);
                Assert.Equal("CONSULTA_REGISTRAL_AUTORIZADA", evento.CodigoError);
                Assert.Null(evento.DetalleHash);
            }
            finally
            {
                httpAccessor.HttpContext = null;
            }
        }, administracion: true);

    [LocalDbFact]
    public Task RegistryImportValidatesBothFormatsAndRechecksConcurrentKeysInSql() => WithDatabaseAsync(async (provider, _, _) =>
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var importacion = scope.ServiceProvider.GetRequiredService<ImportacionCatalogo>();
        var operacion = OperacionCatalogoPrueba();
        using var csv = new MemoryStream(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ImportacionCatalogo.Plantilla("csv")!.Value.Datos) +
            "Matrimonio,M-CSV,2023,2020,Persona A,09900011,Persona B,09900012,si\r\n" +
            "Matrimonio,m-csv,2023,2020,Persona C,,Persona D,,si\r\n" +
            "Nacimiento,N-INVALIDA,2023,2024,Persona E,,,,si\r\n" +
            "Nacimiento,N-CELDA,2023,,=formula,,,,si\r\n"));
        var previo = await importacion.ProcesarAsync(Archivo(csv, "datos.csv"), operacion, null, Ct);
        Assert.Equal(new[] { "Válida", "Duplicada", "Inválida", "Inválida" }, previo.Filas.Select(x => x.Estado));
        Assert.Equal(5, await db.ActasRegistrales.CountAsync());
        csv.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => importacion.ProcesarAsync(Archivo(csv, "datos.csv"),
            new(Guid.NewGuid(), "otro-operador"), previo.Confirmacion, Ct));

        using var libro = ExcelMatrimonio("M-XLSX");
        var validado = await importacion.ProcesarAsync(Archivo(libro, "datos.xlsx"), operacion, null, Ct);
        Assert.Equal("Válida", Assert.Single(validado.Filas).Estado);
        using var formula = ExcelMatrimonio("M-FORMULA", contieneFormula: true);
        await Assert.ThrowsAsync<InvalidDataException>(() => importacion.ProcesarAsync(Archivo(formula, "datos.xlsx"), operacion, null, Ct));

        async Task<ResultadoImportacionCatalogo> ConfirmarAsync()
        {
            await using var otra = provider.CreateAsyncScope();
            using var datos = new MemoryStream(csv.ToArray());
            return await otra.ServiceProvider.GetRequiredService<ImportacionCatalogo>()
                .ProcesarAsync(Archivo(datos, "datos.csv"), operacion, previo.Confirmacion, Ct);
        }
        var concurrentes = await Task.WhenAll(ConfirmarAsync(), ConfirmarAsync());
        Assert.Single(concurrentes.SelectMany(x => x.Filas), x => x.Estado == "Incorporada");
        libro.Position = 0;
        Assert.Equal("Incorporada", Assert.Single((await importacion.ProcesarAsync(Archivo(libro, "datos.xlsx"), operacion, validado.Confirmacion, Ct)).Filas).Estado);
        Assert.Equal(7, await db.ActasRegistrales.CountAsync());
        Assert.Equal(2, await db.AuditoriaLogs.CountAsync(x => x.CodigoError == "ACTA_IMPORTADA"));
        Assert.False(await db.AuditoriaLogs.AnyAsync(x => x.Recurso.Contains("09900011") || x.DetalleHash == "Persona A"));

        var workflows = scope.ServiceProvider.GetRequiredService<MvcWorkflowServices>();
        var existente = await workflows.CreateActaAsync(Matrimonio("M-OMITIDA"));
        using var lote = new MemoryStream(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ImportacionCatalogo.Plantilla("csv")!.Value.Datos) +
            "Matrimonio,M-OMITIDA,2023,2020,Persona A,,Persona B,,si\r\nMatrimonio,M-ACEPTADA,2023,2020,Persona A,,Persona B,,si\r\n"));
        var evaluado = await importacion.ProcesarAsync(Archivo(lote, "omitir.csv"), operacion, null, Ct);
        Assert.Equal(new[] { "Duplicada", "Válida" }, evaluado.Filas.Select(x => x.Estado));
        var trasladada = Matrimonio("M-MOVIDA");
        trasladada.ActaRegistralId = existente.ActaRegistralId;
        Assert.True(await workflows.UpdateActaAsync(trasladada, existente.RowVersion, Ct));
        var confirmada = await importacion.ProcesarAsync(Archivo(lote, "omitir.csv"), operacion, evaluado.Confirmacion, Ct);
        Assert.Equal(new[] { "Omitida", "Incorporada" }, confirmada.Filas.Select(x => x.Estado));
    }, administracion: true);

    [LocalDbFact]
    public Task RegistryImportRejectsInconsistentExcelRowsAndCellsBeforeConfirmation() =>
        WithDatabaseAsync(async (provider, _, _) =>
        {
            await using var scope = provider.CreateAsyncScope();
            var importacion = scope.ServiceProvider.GetRequiredService<ImportacionCatalogo>();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var operacion = OperacionCatalogoPrueba();
            using var valido = ExcelMatrimonio("M-COORDENADAS");
            var previo = await importacion.ProcesarAsync(Archivo(valido, "datos.xlsx"), operacion, null, Ct);
            Assert.NotNull(previo.Confirmacion);
            Action<XElement, XNamespace>[] alteraciones =
            [
                (datos, ns) => datos.Elements(ns + "row").Last().Elements().First().SetAttributeValue("r", "A3"),
                (datos, ns) => datos.Add(new XElement(ns + "row", new XAttribute("r", 2))),
                (datos, ns) => datos.Elements(ns + "row").Last().Add(new XElement(ns + "c", new XAttribute("r", "A2"))),
                (datos, ns) => datos.Elements(ns + "row").Last().Add(new XElement(ns + "c", new XAttribute("r", "XFE2"))),
                (datos, ns) => datos.Elements(ns + "row").Last().Attribute("r")!.Remove(),
                (datos, ns) => datos.Elements(ns + "row").Last().Add(new XElement(ns + "c"))
            ];
            foreach (var alterar in alteraciones)
            {
                using var invalido = ExcelMatrimonio("M-COORDENADAS", alterar: alterar);
                await Assert.ThrowsAsync<InvalidDataException>(() =>
                    importacion.ProcesarAsync(Archivo(invalido, "datos.xlsx"), operacion, null, Ct));
                await Assert.ThrowsAsync<InvalidDataException>(() =>
                    importacion.ProcesarAsync(Archivo(invalido, "datos.xlsx"), operacion, previo.Confirmacion, Ct));
            }
            Assert.False(await db.ActasRegistrales.AnyAsync(x => x.NumeroActa == "M-COORDENADAS"));
            Assert.Empty(await db.AuditoriaLogs.Where(x => x.CodigoError == "ACTA_IMPORTADA").ToListAsync());

            using var conFormato = ExcelMatrimonio("M-ESPACIO", alterar: (datos, ns) =>
                datos.Elements(ns + "row").Last().Add(new XElement(ns + "c", new XAttribute("r", "AA2"))));
            Assert.Equal("Válida", Assert.Single((await importacion.ProcesarAsync(Archivo(conFormato, "datos.xlsx"),
                operacion, null, Ct)).Filas).Estado);
        }, administracion: true);

    [LocalDbFact]
    public Task RegistrySuspensionClosesOnlyProvenUnpaidAndPausesEmissionWithoutTouchingOriginal() => WithDatabaseAsync(async (provider, _, acts) =>
    {
        await AddPersonAsync(provider, "firma-catalogo", PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
        await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
        var preparado = (await PayForAttentionAsync(provider, "cuenta-pagada", acts[0])).ExpedienteId;
        var incierto = await PayForAttentionAsync(provider, "cuenta-incierta", acts[0], AccionSatV2.SimularCobroIncierto);
        var pendiente = (await CreateAsync(provider, "cuenta-impagada", acts[0])).ExpedienteId!.Value;
        var orden = (await EmitirAsync(provider, "cuenta-impagada", pendiente, Guid.NewGuid())).Orden!;
        var original = await ReadEmissionAsync(provider, preparado);
        var plazo = (await ReadAsync(provider, preparado)).PlazoHastaUtc;
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var hashOriginal = await db.OriginalesDigitales.Where(x => x.Id == original.OriginalId).Select(x => x.Hash).SingleAsync();
        var catalogo = scope.ServiceProvider.GetRequiredService<CatalogoRegistral>();
        var version = await VersionActaAsync(db, acts[0]);
        Assert.True(await catalogo.CambiarSuspensionAsync(acts[0], version, true, "Error grave ficticio", OperacionCatalogoPrueba(), Ct));
        Assert.Equal("ACTA_NO_ELEGIBLE", (await CreateAsync(provider, "cuenta-nueva", acts[0])).Codigo);
        Assert.Equal("ACTA_SUSPENDIDA", (await OperarAsync(provider, Operacion(orden, AccionSatV2.Cobrar))).Codigo);
        Assert.False((await OperarAsync(provider, Operacion(incierto, AccionSatV2.Vencer))).Exito);
        Assert.Contains(incierto.ExpedienteId, await SlotsAsync(provider, "cuenta-incierta"));
        Assert.True((await OperarAsync(provider, Operacion(orden, AccionSatV2.Vencer))).Exito);
        Assert.Equal(EstadoExpediente.CerradaSinPago, (await ReadAsync(provider, pendiente)).Expediente.Estado);
        Assert.Empty(await SlotsAsync(provider, "cuenta-impagada"));
        Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, "firma-catalogo", Command(original))).Codigo);
        Assert.Equal(new[] { preparado }, await catalogo.ExpedientesEnRevisionAsync(acts[0], Ct));
        Assert.Equal(original.RevisionPreparacion, (await ReadEmissionAsync(provider, preparado)).RevisionPreparacion);
        Assert.Equal(plazo, (await ReadAsync(provider, preparado)).PlazoHastaUtc);
        Assert.Equal(hashOriginal, await db.OriginalesDigitales.Where(x => x.Id == original.OriginalId).Select(x => x.Hash).SingleAsync());
        Assert.Contains(preparado, await SlotsAsync(provider, "cuenta-pagada"));

        Assert.False(await catalogo.CambiarSuspensionAsync(acts[0], version, false, "Versión anterior", OperacionCatalogoPrueba(), Ct));
        Assert.True(await catalogo.CambiarSuspensionAsync(acts[0], await VersionActaAsync(db, acts[0]), false,
            "Incidencia resuelta", OperacionCatalogoPrueba(), Ct));
        Assert.True((await SignAsync(provider, "firma-catalogo", Command(original))).Exito);
        var archivo = await ReadEmissionAsync(provider, preparado);
        Assert.True(await catalogo.CambiarSuspensionAsync(acts[0], await VersionActaAsync(db, acts[0]), true,
            "Nueva incidencia", OperacionCatalogoPrueba(), Ct));
        Assert.Empty(await catalogo.ExpedientesEnRevisionAsync(acts[0], Ct));
        Assert.Equal(archivo.HashFinal, (await ReadEmissionAsync(provider, preparado)).HashFinal);
        Assert.True(await UseCertAsync(provider, x => x.VerificarPublicaAsync(archivo.CodigoPublico, Ct)));
    }, administracion: true);

    [LocalDbFact]
    public Task RegistrySuspensionAuditRollsBackAndRecordsEachPaidCaseOnce() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string primero = "pago-primero-auditoria";
            const string segundo = "pago-segundo-auditoria";
            var ids = new[] { (await PayForAttentionAsync(provider, primero, acts[0])).ExpedienteId,
                (await PayForAttentionAsync(provider, segundo, acts[0])).ExpedienteId };
            var otro = (await PayForAttentionAsync(provider, "pago-otra-acta", acts[1])).ExpedienteId;
            var plazo = (await ReadAsync(provider, ids[0])).PlazoHastaUtc;
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var version = await VersionActaAsync(db, acts[0]);
            var operacion = OperacionCatalogoPrueba();

            async Task<bool> SuspenderAsync(byte[] esperada)
            {
                await using var intento = provider.CreateAsyncScope();
                return await intento.ServiceProvider.GetRequiredService<CatalogoRegistral>()
                    .CambiarSuspensionAsync(acts[0], esperada, true, "Incidencia registral ficticia", operacion, Ct);
            }

            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE dbo.AuditoriaLogs ADD CONSTRAINT CK_Test_AuditarSuspension
                CHECK ([CodigoError] <> 'REVISION_REGISTRAL_PENDIENTE')
                """);
            await Assert.ThrowsAsync<DbUpdateException>(() => SuspenderAsync(version));
            var pendiente = await db.ActasRegistrales.AsNoTracking().SingleAsync(x => x.ActaRegistralId == acts[0]);
            Assert.False(pendiente.Suspendida);
            Assert.Null(pendiente.MotivoSuspension);
            Assert.Equal(version, pendiente.RowVersion);
            Assert.Empty(await db.AuditoriaLogs.Where(x => x.CorrelationId == operacion.CorrelationId).ToListAsync());
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.AuditoriaLogs DROP CONSTRAINT CK_Test_AuditarSuspension");

            var resultados = await Task.WhenAll(SuspenderAsync(version), SuspenderAsync(version));
            Assert.Single(resultados, x => x);
            Assert.True(await SuspenderAsync(await VersionActaAsync(db, acts[0])));
            var eventos = await db.AuditoriaLogs.Where(x => x.CorrelationId == operacion.CorrelationId).ToListAsync();
            Assert.Single(eventos, x => x.CodigoError == "ACTA_SUSPENDIDA");
            Assert.Equal(ids.Order(), eventos.Where(x => x.CodigoError == "REVISION_REGISTRAL_PENDIENTE")
                .Select(x => x.ExpedienteId!.Value).Order());
            Assert.DoesNotContain(eventos, x => x.ExpedienteId == otro);
            Assert.Equal(plazo, (await ReadAsync(provider, ids[0])).PlazoHastaUtc);
            Assert.Contains(ids[0], await SlotsAsync(provider, primero));
            Assert.Contains(ids[1], await SlotsAsync(provider, segundo));
        }, administracion: true);

    [LocalDbFact]
    public Task RegistrySuspensionAndCashierSerializeOnTheAct() => WithDatabaseAsync(async (provider, _, acts) =>
    {
        const string propietario = "cuenta-carrera-suspension";
        var id = (await CreateAsync(provider, propietario, acts[0])).ExpedienteId!.Value;
        var orden = (await EmitirAsync(provider, propietario, id, Guid.NewGuid())).Orden!;
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var version = await VersionActaAsync(db, acts[0]);
        var suspender = scope.ServiceProvider.GetRequiredService<CatalogoRegistral>()
            .CambiarSuspensionAsync(acts[0], version, true, "Revisión de carrera", OperacionCatalogoPrueba(), Ct);
        var cobrar = OperarAsync(provider, Operacion(orden, AccionSatV2.Cobrar));
        await Task.WhenAll(suspender, cobrar);
        Assert.True(await suspender);
        var pago = await cobrar;
        var solicitud = await ReadAsync(provider, id);
        Assert.Contains(pago.Codigo, new[] { "PAGO_CONFIRMADO", "ACTA_SUSPENDIDA" });
        if (pago.Codigo == "PAGO_CONFIRMADO")
        {
            Assert.NotNull(solicitud.PagoConfirmadoUtc);
            Assert.Contains(id, await scope.ServiceProvider.GetRequiredService<CatalogoRegistral>().ExpedientesEnRevisionAsync(acts[0], Ct));
            Assert.False((await OperarAsync(provider, Operacion(orden, AccionSatV2.Vencer))).Exito);
        }
        else
        {
            Assert.Null(solicitud.PagoConfirmadoUtc);
            Assert.True((await OperarAsync(provider, Operacion(orden, AccionSatV2.Vencer))).Exito);
            Assert.Equal(EstadoExpediente.CerradaSinPago, (await ReadAsync(provider, id)).Expediente.Estado);
        }
    }, administracion: true);

    private static ActaEditViewModel Matrimonio(string numero) => new()
    {
        TipoActa = TipoActa.Matrimonio, NumeroActa = numero, Anio = 2023, AnioHecho = 2020,
        TitularPrincipal = "Contrayente ficticio A", DniTitularPrincipal = "09900012", TitularSecundario = "Contrayente ficticio B",
        DniTitularSecundario = "09900013", VisibleEnConsulta = true
    };

    private static OperationContext OperacionCatalogoPrueba() => new(Guid.NewGuid(), "operador-ficticio");
    private static Task<byte[]> VersionActaAsync(AuditoriaDbContext db, Guid id) =>
        db.ActasRegistrales.Where(x => x.ActaRegistralId == id).Select(x => x.RowVersion).SingleAsync();
    private static FormFile Archivo(Stream stream, string nombre) => new(stream, 0, stream.Length, "archivo", nombre);

    private static MemoryStream ExcelMatrimonio(string numero, bool contieneFormula = false, Action<XElement, XNamespace>? alterar = null)
    {
        var stream = new MemoryStream();
        stream.Write(ImportacionCatalogo.Plantilla("xlsx")!.Value.Datos);
        stream.Position = 0;
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            var hoja = zip.GetEntry("xl/worksheets/sheet1.xml")!;
            XDocument documento;
            using (var entrada = hoja.Open())
                documento = XDocument.Load(entrada);
            var espacio = documento.Root!.Name.Namespace;
            var valores = new[] { "Matrimonio", numero, "2023", "2021", "Persona A", "", "Persona B", "", "si" };
            var celdas = valores.Select((valor, i) => new XElement(espacio + "c", new XAttribute("r", $"{(char)('A' + i)}2"),
                new XAttribute("t", "inlineStr"), contieneFormula && i == 4 ? new XElement(espacio + "f", "1+1")
                    : new XElement(espacio + "is", new XElement(espacio + "t", valor))));
            var datos = documento.Root!.Element(espacio + "sheetData")!;
            datos.Add(new XElement(espacio + "row", new XAttribute("r", 2), celdas));
            alterar?.Invoke(datos, espacio);
            hoja.Delete();
            using var salida = zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
            documento.Save(salida);
        }
        stream.Position = 0;
        return stream;
    }
}
