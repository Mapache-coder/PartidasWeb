using System.Net;
using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PartidasWeb.Controllers;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;
using Xunit.Abstractions;

namespace PartidasWeb.Tests;

public sealed class SecurityWorkflowTests : IClassFixture<SecurityWorkflowTests.Portal>
{
    private readonly Portal portal;
    private readonly ITestOutputHelper output;

    public SecurityWorkflowTests(Portal portal, ITestOutputHelper output)
    {
        this.portal = portal;
        this.output = output;
    }

    [Fact]
    public async Task CatalogRequiresLivePermissionAndRejectsStaleOrUnprotectedWrites()
    {
        using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var worker = await portal.SignInAsync("operador", LoginProfile.PersonalMunicipal);
        using var maintainer = await portal.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        using var administrator = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        using var signer = await portal.SignInAsync("firmante", LoginProfile.PersonalMunicipal);
        using var visitor = portal.Client();

        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/Cuenta/Login")).StatusCode);
        foreach (var client in new[] { visitor, citizen, worker, administrator, signer })
        {
            foreach (var action in new[] { "Index", $"Details/{portal.Record}", "Create", $"Edit/{portal.Record}" })
                Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/RegistroCivil/" + action)).StatusCode);
        }

        const string createPath = "/RegistroCivil/Create";
        const string editPath = "/RegistroCivil/Edit";
        var form = new Dictionary<string, string>
        {
            ["TipoActa"] = "0", ["NumeroActa"] = "999", ["Anio"] = "2026", ["TitularPrincipal"] = "Alta ficticia"
        };
        var create = await Portal.ReadFormAsync(maintainer, createPath);
        using (var unprotected = await Portal.PostAsync(maintainer, createPath, form))
            Assert.Equal(HttpStatusCode.BadRequest, unprotected.StatusCode);
        Assert.False(await portal.HasActaAsync("999"));
        form["__RequestVerificationToken"] = Portal.Token(create);
        using (var created = await Portal.PostAsync(maintainer, createPath, form))
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.True(await portal.HasActaAsync("999"));

        var counts = await portal.CountRecordsAsync();
        using (var duplicate = await Portal.PostAsync(maintainer, createPath, form))
        {
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            var html = WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync());
            Assert.Contains("Ya existe un acta con el mismo tipo, número y año", html);
            Assert.Contains("Alta ficticia", html);
        }
        Assert.Equal(counts, await portal.CountRecordsAsync());

        portal.FailNextCatalogSave();
        form["NumeroActa"] = "998";
        using (var persistenceError = await Portal.PostAsync(maintainer, createPath, form))
            Assert.Equal(HttpStatusCode.InternalServerError, persistenceError.StatusCode);
        Assert.Equal(counts, await portal.CountRecordsAsync());

        var edit = await Portal.ReadFormAsync(maintainer, $"{editPath}/{portal.Record}");
        form["ActaRegistralId"] = portal.Record.ToString();
        form["NumeroActa"] = "900";
        form["TitularPrincipal"] = "Edición ficticia";
        form["Motivo"] = "Corrección de datos ficticios";
        form["VisibleEnConsulta"] = "true";
        form["RowVersion"] = Convert.ToBase64String(new byte[8]);
        form["__RequestVerificationToken"] = Portal.Token(edit);
        using (var stale = await Portal.PostAsync(maintainer, editPath, form))
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(Portal.PrivateName, await portal.GetNameAsync());

        form["RowVersion"] = Convert.ToBase64String(Portal.Version);
        form["NumeroActa"] = "999";
        using (var duplicateEdit = await Portal.PostAsync(maintainer, editPath, form))
            Assert.Equal(HttpStatusCode.Conflict, duplicateEdit.StatusCode);
        Assert.Equal(Portal.PrivateName, await portal.GetNameAsync());
        form["NumeroActa"] = "900";
        using (var saved = await Portal.PostAsync(maintainer, editPath, form))
        {
            Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
            Assert.Equal($"/RegistroCivil/Details/{portal.Record}", saved.Headers.Location?.OriginalString);
        }
        Assert.Equal("Edición ficticia", await portal.GetNameAsync());

        var audit = await portal.AuditAsync();
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Create" && entry.Resultado == ResultadoAuditoria.Exito);
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Create" && entry.Resultado == ResultadoAuditoria.Error && entry.CodigoError == "ERROR_MVC");
        foreach (var action in new[] { "RegistroCivil.Create", "RegistroCivil.Edit" })
            Assert.Contains(audit, entry => entry.Operacion == action && entry.Resultado == ResultadoAuditoria.Rechazo && entry.CodigoError == "ACTA_DUPLICADA");
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Edit" && entry.CodigoError == "CONFLICTO_CONCURRENCIA");
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Edit" && entry.CodigoError == "ACCESO_DENEGADO");
        Assert.DoesNotContain(audit, entry => entry.ActorId is "80000001" or "mantenimiento");

        await portal.RevokeMaintenanceAsync();
        form["TitularPrincipal"] = "Cambio sin permiso";
        using (var forbidden = await Portal.PostAsync(maintainer, editPath, form))
        {
            Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
            Assert.StartsWith("/Cuenta/AccesoDenegado", forbidden.Headers.Location?.AbsolutePath);
        }
        Assert.Equal("Edición ficticia", await portal.GetNameAsync());
    }

    [Fact]
    public async Task CitizenOwnershipAndWorkerAssignmentAreEnforcedWithoutLegacyWrites()
    {
        using var owner = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var other = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
        using var unbound = await portal.SignInAsync("80000003", LoginProfile.Ciudadano);
        using var worker = await portal.SignInAsync("operador", LoginProfile.PersonalMunicipal);
        using var signer = await portal.SignInAsync("firmante", LoginProfile.PersonalMunicipal);
        using var administrator = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        using var visitor = portal.Client();

        var invalidLogin = await Portal.ReadFormAsync(visitor, "/Cuenta/Login");
        using (var denied = await Portal.PostAsync(visitor, "/Cuenta/Login", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(invalidLogin), ["Profile"] = "Ciudadano",
            ["UserName"] = "80000001", ["Password"] = "Incorrecta!123"
        }))
        {
            Assert.Equal(HttpStatusCode.OK, denied.StatusCode);
            Assert.Contains("No se pudo validar el usuario", WebUtility.HtmlDecode(await denied.Content.ReadAsStringAsync()));
        }
        Assert.Equal(HttpStatusCode.Redirect, (await visitor.GetAsync("/RegistroCivil/Seguimiento")).StatusCode);
        Assert.Contains(await portal.AuditAsync(), entry =>
            entry.Operacion == "Cuenta.Login" && entry.Resultado == ResultadoAuditoria.Rechazo);

        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/RegistroCivil/Seguimiento/{portal.Request}")).StatusCode);
        var correction = await Portal.ReadFormAsync(owner, $"/RegistroCivil/Subsanacion/{portal.Correction}");
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/RegistroCivil/Subsanacion/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/RegistroCivil/Subsanacion/{portal.Correction}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/RegistroCivil/Seguimiento/{portal.Request}")).StatusCode);
        Assert.DoesNotContain("SIN-VINCULO-CIUDADANO", await unbound.GetStringAsync("/RegistroCivil/Seguimiento"));
        Assert.Contains("data-tramites-activos>4</span>", await owner.GetStringAsync("/"));
        Assert.Contains("data-tramites-activos>0</span>", await unbound.GetStringAsync("/"));
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/RegistroCivil/Descargar/{portal.Request}")).StatusCode);
        var before = await portal.CountRecordsAsync();
        using (var request = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(correction),
            ["TipoActa"] = "0", ["CiudadanoId"] = "80000001", ["NumeroActa"] = "888", ["Anio"] = "2026"
        }))
            Assert.Equal(HttpStatusCode.BadRequest, request.StatusCode);
        Assert.Equal(before, await portal.CountRecordsAsync());

        var inbox = await Portal.ReadFormAsync(worker, "/MesaPartes/Bandeja");
        Assert.Contains("ASIGNADO", inbox);
        Assert.DoesNotContain("EXPIRADO", inbox);
        Assert.DoesNotContain("SIN-VINCULO", inbox);
        Assert.Equal(HttpStatusCode.OK, (await worker.GetAsync($"/MesaPartes/Revisar/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.GetAsync($"/MesaPartes/Revisar/{portal.Expired}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.GetAsync($"/MesaPartes/Revisar/{portal.Unassigned}")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await signer.GetAsync($"/MesaPartes/Revisar/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await administrator.GetAsync($"/MesaPartes/Revisar/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await administrator.GetAsync("/MesaPartes/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await worker.GetAsync("/MesaPartes/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await signer.GetAsync("/MesaPartes/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await worker.GetAsync("/MesaPartes/ReportesAsignados")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await administrator.GetAsync("/MesaPartes/ReportesAsignados")).StatusCode);
    }

    [Fact]
    public async Task AdministrativeReportsRevalidateCapabilityAndEnabledAccount()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        var permiso = new Claim(PortalPolicies.TipoPermiso, PortalPolicies.ConsultarPanelAdministrativo);
        await isolated.UpdateAdministratorAsync(async (users, user) => Assert.True((await users.AddClaimAsync(user, permiso)).Succeeded));
        using var admin = await isolated.SignInAsync("administrador", LoginProfile.PersonalMunicipal);

        var allowed = await admin.GetAsync("/MesaPartes/Reportes");
        Assert.Equal("/Administracion", allowed.Headers.Location?.OriginalString.TrimEnd('/'));
        var inicio = await admin.GetStringAsync("/");
        Assert.Contains("Panel administrativo", inicio);
        Assert.Contains("Resumen del sistema", inicio);
        await isolated.UpdateAdministratorAsync(async (users, user) => Assert.True((await users.RemoveClaimAsync(user, permiso)).Succeeded));
        foreach (var route in new[] { "/MesaPartes/Reportes", "/Administracion", "/MesaPartes/ReportesAsignados" })
        {
            var denied = await admin.GetAsync(route);
            Assert.Contains("/Cuenta/AccesoDenegado", denied.Headers.Location?.OriginalString ?? "");
        }
        inicio = await admin.GetStringAsync("/");
        Assert.DoesNotContain("Panel administrativo", inicio);
        Assert.DoesNotContain("Resumen del sistema", inicio);
        Assert.DoesNotContain("href=\"/MesaPartes/Reportes\"", inicio);
        await isolated.UpdateAdministratorAsync(async (users, user) =>
        {
            Assert.True((await users.AddClaimAsync(user, permiso)).Succeeded);
            user.MunicipalDeshabilitado = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        });
        var disabled = await admin.GetAsync("/MesaPartes/Reportes");
        Assert.Contains("/Cuenta/AccesoDenegado", disabled.Headers.Location?.OriginalString ?? "");
    }

    [Fact]
    public async Task AuthenticatedRegistrySearchUsesOnlyFormDataAndKeepsDniOutOfGeneratedUrls()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        using var owner = await isolated.SignInAsync("80000003", LoginProfile.Ciudadano);
        using var visitor = isolated.Client();
        using var municipal = await isolated.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        const string path = "/RegistroCivil/BuscarAutenticada";
        const string dni = "80000100";
        const string otherDni = "80000199";
        var form = await owner.GetStringAsync(path);
        var token = Portal.Token(form);
        var criteria = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["Tipo"] = "0", ["Dni"] = dni, ["AnioHecho"] = "2024"
        };

        using var onlyInQuery = await Portal.PostAsync(owner, $"{path}?Dni={dni}",
            new(criteria.Where(field => field.Key != "Dni")));
        using var mixed = await Portal.PostAsync(owner, $"{path}?dNi={otherDni}&Tipo=1&AnioHecho=2025", criteria);
        using var wrongPath = await Portal.PostAsync(owner, $"{path}/{otherDni}", criteria);
        using var invalidForm = await Portal.PostAsync(owner, path, new(criteria) { ["AnioHecho"] = otherDni });
        using var unauthenticated = await visitor.GetAsync($"{path}?Dni={dni}");
        using var denied = await municipal.GetAsync($"{path}/{otherDni}?Dni={dni}");
        Assert.Equal("/Cuenta/Login", unauthenticated.Headers.Location?.AbsolutePath);
        Assert.Equal("/Cuenta/AccesoDenegado", denied.Headers.Location?.AbsolutePath);

        foreach (var response in new[] { onlyInQuery, mixed, wrongPath })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var rejected = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain(dni, rejected);
            Assert.DoesNotContain(otherDni, rejected);
            Assert.DoesNotContain("name=\"seleccion\"", rejected);
            Assert.Null(response.Headers.Location);
        }
        Assert.Equal(HttpStatusCode.BadRequest, invalidForm.StatusCode);
        var invalidYear = WebUtility.HtmlDecode(await invalidForm.Content.ReadAsStringAsync());
        Assert.Contains("Ingresa un año válido", invalidYear);
        Assert.Contains("aria-invalid=\"true\"", invalidYear);
        Assert.Contains("aria-describedby=\"busqueda-anio-error\"", invalidYear);
        Assert.Matches("<span[^>]*id=\"busqueda-anio-error\"[^>]*>Ingresa un año válido", invalidYear);
        Assert.Equal(dni, Portal.Field(invalidYear, "Dni"));
        Assert.DoesNotContain(otherDni, invalidYear);
        Assert.DoesNotContain("name=\"seleccion\"", invalidYear);
        using var missing = await Portal.PostAsync(owner, path, new(criteria) { ["Dni"] = otherDni });
        var missingHtml = WebUtility.HtmlDecode(await missing.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, missing.StatusCode);
        Assert.Contains("No hay coincidencias", missingHtml);
        Assert.Equal(otherDni, Portal.Field(missingHtml, "Dni"));
        foreach (var response in new[] { unauthenticated, denied })
        {
            var url = Uri.UnescapeDataString(response.Headers.Location!.OriginalString);
            Assert.DoesNotContain(dni, url);
            Assert.DoesNotContain(otherDni, url);
            Assert.Contains($"ReturnUrl={path}", url);
        }

        using var withoutToken = await Portal.PostAsync(owner, path, new(criteria.Where(field => field.Key != "__RequestVerificationToken")));
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
        using var valid = await Portal.PostAsync(owner, path, criteria);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        var results = await valid.Content.ReadAsStringAsync();
        Assert.Contains("name=\"seleccion\"", results);
        Assert.Contains(Portal.PrivateName, WebUtility.HtmlDecode(results));
        foreach (Match match in Regex.Matches(results, "\\b(?:action|href)=\"([^\"]+)\""))
            Assert.DoesNotContain(dni, Uri.UnescapeDataString(WebUtility.HtmlDecode(match.Groups[1].Value)));

        using var selected = await Portal.PostAsync(owner, "/RegistroCivil/SeleccionarActa", new()
        {
            ["seleccion"] = Portal.Field(results, "seleccion"), ["__RequestVerificationToken"] = Portal.Token(results)
        });
        Assert.Equal(HttpStatusCode.OK, selected.StatusCode);
        var confirmation = await selected.Content.ReadAsStringAsync();
        Assert.DoesNotContain(dni, confirmation);
        using var created = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar",
            new(Portal.Confirmacion(confirmation)) { ["__RequestVerificationToken"] = Portal.Token(confirmation) });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.DoesNotContain(dni, Uri.UnescapeDataString(created.Headers.Location!.OriginalString));

        const string operation = "RegistroCivil.BuscarAutenticada";
        await isolated.WaitForAuditAsync(rows => rows.Any(row => row.Operacion == operation &&
            row.CodigoError == "CONSULTA_REGISTRAL_AUTORIZADA"));
        var audit = (await isolated.AuditAsync()).Where(row => row.Operacion == operation).ToList();
        Assert.Contains(audit, row => row.Resultado == ResultadoAuditoria.Rechazo && row.CodigoError == "CRITERIO_REGISTRAL_INVALIDO");
        Assert.All(audit, row =>
        {
            var data = $"{row.ActorId} {row.Recurso} {row.CodigoError}";
            Assert.DoesNotContain(dni, data);
            Assert.DoesNotContain(otherDni, data);
        });
        isolated.FailNextAuditFor(operation);
        using var rejectedWithAuditFailure = await Portal.PostAsync(owner, $"{path}?Dni={otherDni}", criteria);
        Assert.Equal(HttpStatusCode.BadRequest, rejectedWithAuditFailure.StatusCode);
        var diagnosticPrefix = $"Fallo de auditoría de {operation}";
        await isolated.WaitForDiagnosticAsync(diagnosticPrefix);
        var diagnostic = Assert.Single(isolated.Diagnostics, line => line.StartsWith(diagnosticPrefix, StringComparison.Ordinal));
        Assert.DoesNotContain(dni, diagnostic);
        Assert.DoesNotContain(otherDni, diagnostic);
    }

    [Fact]
    public async Task CitizenRequestsRequireConfirmationAndProtectOwnership()
    {
        await using var portal = new Portal();
        await portal.InitializeAsync();
        using var owner = await portal.SignInAsync("80000003", LoginProfile.Ciudadano);
        using var other = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
        var page = await owner.GetStringAsync("/RegistroCivil/BuscarAutenticada");
        var criteria = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(page), ["Busqueda.TipoActa"] = "0",
            ["Busqueda.NumeroActa"] = "901", ["Busqueda.Anio"] = "2026"
        };
        using var unavailable = await Portal.PostAsync(owner, "/RegistroCivil/PrepararSolicitud", criteria);
        Assert.Equal(HttpStatusCode.NotFound, unavailable.StatusCode);
        criteria["Busqueda.NumeroActa"] = "900";
        using var legacy = await Portal.PostAsync(owner, "/RegistroCivil/PrepararSolicitud", criteria);
        Assert.Equal(HttpStatusCode.NotFound, legacy.StatusCode);
        using var legacySearch = await Portal.PostAsync(owner, "/RegistroCivil/BuscarAutenticada", new()
        {
            ["__RequestVerificationToken"] = Portal.Token(page), ["Tipo"] = "0", ["Numero"] = "900", ["AnioRegistral"] = "2026"
        });
        Assert.Equal(HttpStatusCode.BadRequest, legacySearch.StatusCode);
        using var direct = await Portal.PostAsync(owner, "/RegistroCivil/SeleccionarActa", new()
        {
            ["__RequestVerificationToken"] = Portal.Token(page), ["id"] = portal.Record.ToString()
        });
        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);

        var confirmation = await Portal.PrepararSolicitudAsync(owner, "80000100");
        Assert.DoesNotContain("80000100", confirmation);
        Assert.Contains("13.40", confirmation);
        Assert.Contains(Portal.PrivateName, WebUtility.HtmlDecode(confirmation));
        var fields = Portal.Confirmacion(confirmation);
        fields["CiudadanoId"] = "80000002";
        fields["Importe"] = "0.01";
        using var missingToken = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        fields["__RequestVerificationToken"] = Portal.Token(confirmation);
        var before = await portal.CountRecordsAsync();
        using var anotherSession = await portal.SignInAsync("80000003", LoginProfile.Ciudadano);
        var anotherPage = await anotherSession.GetStringAsync("/RegistroCivil/Solicitar");
        var alien = new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = Portal.Token(anotherPage) };
        using var rejected = await Portal.PostAsync(anotherSession, "/RegistroCivil/Solicitar", alien);
        Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
        var withoutSelection = new Dictionary<string, string>(fields);
        withoutSelection.Remove("Seleccion");
        using var directRequest = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", withoutSelection);
        Assert.Equal(HttpStatusCode.NotFound, directRequest.StatusCode);
        Assert.Equal(before, await portal.CountRecordsAsync());
        using var created = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var detail = created.Headers.Location!.OriginalString;
        using var replay = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(detail, replay.Headers.Location!.OriginalString);
        fields["Clave"] = Guid.NewGuid().ToString();
        using var tampered = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(HttpStatusCode.NotFound, tampered.StatusCode);
        var preparedAgain = await Portal.PrepararSolicitudAsync(owner, "80000100");
        fields = Portal.Confirmacion(preparedAgain);
        fields["__RequestVerificationToken"] = Portal.Token(preparedAgain);
        using var duplicate = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var status = await owner.GetStringAsync(detail);
        Assert.Contains("Pendiente de pago", status);
        Assert.Contains("Historial", status);
        Assert.DoesNotContain("80000100", status);
        var request = status.Substring(status.IndexOf("V2-", StringComparison.Ordinal), 35);
        Assert.Contains("Solicitud registrada", status);
        Assert.Contains("portal-timeline", status);
        Assert.Contains("data-copy-reference", status);
        var ownerHome = await owner.GetStringAsync("/");
        Assert.Contains("data-cupos-disponibles>2</span>", ownerHome);
        Assert.Contains("data-tramites-activos>1</span>", ownerHome);
        Assert.Contains("data-partidas-entregadas>0</span>", ownerHome);
        Assert.Contains($"href=\"{detail}\"", ownerHome);
        Assert.Contains("Pendiente de pago", ownerHome);
        Assert.Contains("<time datetime=", ownerHome);
        Assert.DoesNotContain(request, ownerHome);
        var otherHome = await other.GetStringAsync("/");
        Assert.Contains("data-cupos-disponibles>3</span>", otherHome);
        Assert.Contains("data-tramites-activos>0</span>", otherHome);
        Assert.Contains("data-partidas-entregadas>0</span>", otherHome);
        Assert.DoesNotContain(detail, otherHome);
        var links = Regex.Matches(status, """<a\b[^>]*\bhref="(?<url>[^"]+)"[^>]*>(?<body>.*?)</a>""", RegexOptions.Singleline);
        var backLink = Assert.Single(links.Cast<Match>(), link => link.Groups["body"].Value.Trim() == "Volver a Mis trámites");
        var headerLink = Assert.Single(links.Cast<Match>(), link =>
            WebUtility.HtmlDecode(link.Groups["body"].Value).Contains(">Mis trámites</span>", StringComparison.Ordinal));
        Assert.Equal(new[] { "/RegistroCivil/Seguimiento", "/RegistroCivil/Seguimiento" },
            new[] { backLink.Groups["url"].Value, headerLink.Groups["url"].Value });
        var assistant = status[status.IndexOf("id=\"asistente-informativo\"", StringComparison.Ordinal)..];
        Assert.Contains("href=\"/RegistroCivil/Seguimiento\"", assistant);
        Assert.DoesNotContain(detail, assistant);
        var list = await owner.GetStringAsync(backLink.Groups["url"].Value);
        Assert.Contains(request, list);
        Assert.Contains("Filtrar trámites", list);
        Assert.DoesNotContain(request, await other.GetStringAsync("/RegistroCivil/Seguimiento"));
        using var notOwned = await other.GetAsync(detail);
        Assert.Equal(HttpStatusCode.NotFound, notOwned.StatusCode);
        using var visitor = portal.Client();
        Assert.Equal(HttpStatusCode.Redirect, (await visitor.GetAsync(detail)).StatusCode);
        using var incomplete = await portal.StartLoginAsync(visitor, "80000002", LoginProfile.Ciudadano);
        Assert.Equal(HttpStatusCode.Redirect, (await visitor.GetAsync(detail)).StatusCode);
        var after = await portal.CountRecordsAsync();
        Assert.Equal((before.Item1, before.Item2 + 1), after);
        await portal.AddOwnActAsync("80000003");
        var own = await Portal.PrepararSolicitudAsync(owner, "80000003", TipoActa.Matrimonio);
        fields = Portal.Confirmacion(own);
        fields["__RequestVerificationToken"] = Portal.Token(own);
        Assert.Contains("Contrayente ficticio", own);
        using var requestedOwnAct = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(HttpStatusCode.Redirect, requestedOwnAct.StatusCode);
        Assert.NotEqual(detail, requestedOwnAct.Headers.Location!.OriginalString);
        var audit = await portal.AuditAsync();
        Assert.Contains(audit, x => x.Operacion == "RegistroCivil.Solicitar" && x.CodigoError == "CREADA" && x.ExpedienteId != null);
        Assert.Contains(audit, x => x.Operacion == "RegistroCivil.Solicitar" && x.CodigoError == "SOLICITUD_ACTIVA_DUPLICADA" &&
            x.Resultado == ResultadoAuditoria.Rechazo && x.ExpedienteId == null && x.CorrelationId != Guid.Empty);
        Assert.Contains(audit, x => x.Operacion == "RegistroCivil.Seguimiento" && x.CodigoError == "ACCESO_DENEGADO" && x.ExpedienteId == null);
        portal.FailNextAuditFor("RegistroCivil.Seguimiento");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(detail)).StatusCode);
        await portal.WaitForDiagnosticAsync("Fallo de auditoría de RegistroCivil.Seguimiento");
    }

    [Fact]
    public async Task SimulatedSatOrdersAndCashierUseLivePermissionsAndServerAmounts()
    {
        await using var portal = new Portal();
        await portal.InitializeAsync();
        using var owner = await portal.SignInAsync("80000004", LoginProfile.Ciudadano);
        using var other = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
        using var cashier = await portal.SignInAsync("caja-sat", LoginProfile.PersonalMunicipal);
        using var noGrant = await portal.SignInAsync("caja-sin-concesion", LoginProfile.PersonalMunicipal);
        using var administrator = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        var page = await Portal.PrepararSolicitudAsync(owner, "80000100");
        var confirmation = Portal.Confirmacion(page);
        confirmation["__RequestVerificationToken"] = Portal.Token(page);
        using var request = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", confirmation);
        Assert.Equal(HttpStatusCode.Redirect, request.StatusCode);
        var id = request.Headers.Location!.OriginalString.Split('/').Last();
        await portal.MarcarSolicitudHistoricaAsync(Guid.Parse(id));
        var orderRoute = "/PagosSat/Orden/" + id;
        var issue = await owner.GetStringAsync(orderRoute);
        var issueFields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(issue), ["clave"] = Portal.Field(issue, "clave")
        };
        using var created = await Portal.PostAsync(owner, "/PagosSat/Emitir/" + id, issueFields);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        var print = created.Headers.Location!.OriginalString;
        var printable = await owner.GetStringAsync(print);
        Assert.Contains("13.40", printable);
        Assert.DoesNotContain("80000100", printable);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(print)).StatusCode);
        var reference = print.Split('=').Last();
        var codeRoute = "/PagosSat/Codigo?referencia=" + reference;
        using var svg = await owner.GetAsync(codeRoute);
        Assert.Equal("image/svg+xml", svg.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(codeRoute)).StatusCode);
        using var retry = await Portal.PostAsync(owner, "/PagosSat/Emitir/" + id, issueFields);
        Assert.Equal(print, retry.Headers.Location!.OriginalString);

        var caja = "/PagosSat/Caja?referencia=" + reference;
        Assert.Equal(HttpStatusCode.Redirect, (await noGrant.GetAsync(caja)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await administrator.GetAsync(caja)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await owner.GetAsync(caja)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cashier.GetAsync(caja + "%0D%0A")).StatusCode);
        var form = await cashier.GetStringAsync(caja);
        var badReceipt = new Dictionary<string, string> { ["comprobante"] = "invalido" };
        Assert.Equal(HttpStatusCode.BadRequest, (await Portal.PostAsync(cashier, "/PagosSat/RecibirEvidencia", badReceipt)).StatusCode);
        badReceipt["__RequestVerificationToken"] = Portal.Token(form);
        Assert.Equal(HttpStatusCode.Redirect, (await Portal.PostAsync(noGrant, "/PagosSat/RecibirEvidencia", badReceipt)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Portal.PostAsync(cashier, "/PagosSat/RecibirEvidencia", badReceipt)).StatusCode);
        var fields = new Dictionary<string, string>
        {
            ["referencia"] = reference, ["expedienteId"] = id, ["importe"] = "13.40", ["moneda"] = "PEN",
            ["clave"] = Portal.Field(form, "clave"), ["accion"] = "Cobrar"
        };
        using var noToken = await Portal.PostAsync(cashier, "/PagosSat/Registrar", fields);
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
        fields["__RequestVerificationToken"] = Portal.Token(form);
        fields["moneda"] = "USD";
        using var invalid = await Portal.PostAsync(cashier, "/PagosSat/Registrar", fields);
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        fields["moneda"] = "PEN";
        using var paid = await Portal.PostAsync(cashier, "/PagosSat/Registrar", fields);
        Assert.Equal(HttpStatusCode.Redirect, paid.StatusCode);
        Assert.Contains("Pagada", await owner.GetStringAsync(print));
        await portal.RevokeSatAsync();
        portal.FailNextAuditFor("PagosSat.Registrar");
        using var revoked = await Portal.PostAsync(cashier, "/PagosSat/Registrar", fields);
        Assert.Equal(HttpStatusCode.Redirect, revoked.StatusCode);
        await portal.WaitForDiagnosticAsync("Fallo de auditoría de PagosSat.Registrar");
        var audits = await portal.AuditAsync();
        Assert.Contains(audits, a => a.Operacion == "PagosSat.Registrar" && a.CodigoError == "PAGO_CONFIRMADO" &&
            a.ExpedienteId == Guid.Parse(id) && a.CorrelationId != Guid.Empty);
        Assert.Contains(audits, a => a.Operacion == "PagosSat.Registrar" && a.CodigoError == "TARIFA_NO_COINCIDE" &&
            a.Resultado == ResultadoAuditoria.Rechazo);
        Assert.Contains(audits, a => a.Operacion == "PagosSat.RecibirEvidencia" &&
            a.CodigoError == "EVIDENCIA_INVALIDA" && a.Resultado == ResultadoAuditoria.Rechazo && a.ExpedienteId == null);
        Assert.DoesNotContain(audits.Where(x => x.Operacion.StartsWith("PagosSat.", StringComparison.Ordinal)),
            x => x.Recurso.Contains(reference, StringComparison.Ordinal));
    }

    [Fact]
    public async Task CertificationRoutesRequireCompleteSessionExplicitGrantAndAntiforgery()
    {
        using var incomplete = portal.Client();
        using var challenge = await portal.StartLoginAsync(incomplete, "80000001", LoginProfile.Ciudadano);
        Assert.Equal(HttpStatusCode.OK, challenge.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await incomplete.GetAsync($"/RegistroCivil/Descargar/{portal.Request}")).StatusCode);

        using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var registrar = await portal.SignInAsync("firmante", LoginProfile.PersonalMunicipal);
        using var signer = await portal.SignInAsync("firmante-autorizado", LoginProfile.PersonalMunicipal);
        const string inbox = "/Certificacion/Bandeja";
        const string sign = "/Certificacion/Firmar";
        Assert.Equal(HttpStatusCode.Redirect, (await citizen.GetAsync(inbox)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await registrar.GetAsync(inbox)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Portal.PostAsync(registrar, sign, new())).StatusCode);
        var form = await signer.GetStringAsync(inbox);
        var fields = new Dictionary<string, string>
        {
            ["ExpedienteId"] = portal.Request.ToString(), ["RevisionPreparacion"] = Guid.NewGuid().ToString(),
            ["RevisionOriginal"] = Guid.NewGuid().ToString(), ["Clave"] = Guid.NewGuid().ToString()
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await Portal.PostAsync(signer, sign, fields)).StatusCode);
        fields["__RequestVerificationToken"] = Portal.Token(form);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Portal.PostAsync(signer, sign, fields)).StatusCode);
        Assert.Contains(await portal.AuditAsync(), x => x.Operacion == "Certificacion.Firmar" &&
            x.Resultado == ResultadoAuditoria.Error && x.CodigoError == "ALMACEN_NO_DISPONIBLE" && x.CorrelationId != Guid.Empty);
    }

    [Fact]
    public async Task PublicResponseIsNeutralAndAuditRecordsActualOutcomes()
    {
        using var visitor = portal.Client();
        using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        const string path = "/MesaPartes/Validar";
        var neutral = await visitor.GetStringAsync(path);
        Assert.Contains("No hay una emisión verificable para esta consulta.", neutral);
        foreach (var query in new[] { $"?id={portal.Request}", "?id=invalido", $"?codigo={Guid.NewGuid()}" })
            Assert.Equal(neutral, await visitor.GetStringAsync(path + query));
        var signedIn = await citizen.GetStringAsync(path + $"?id={portal.Request}");
        Assert.Contains("No hay una emisión verificable para esta consulta.", signedIn);
        Assert.DoesNotContain(portal.Request.ToString(), signedIn);
        Assert.DoesNotContain(Portal.PrivateName, signedIn);
        Assert.DoesNotContain("80000001", signedIn);
        Assert.DoesNotContain("/MesaPartes/Revisar", signedIn);
        Assert.DoesNotContain(Portal.PrivateName, neutral);
        Assert.DoesNotContain("80000001", neutral);
        Assert.DoesNotContain("Firma digital", neutral);
        Assert.DoesNotContain("/MesaPartes/Revisar", neutral);

        var searchForm = await Portal.ReadFormAsync(citizen, "/RegistroCivil/Buscar");
        using var search = await Portal.PostAsync(citizen, "/RegistroCivil/Buscar", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(searchForm),
            ["TipoActa"] = "0", ["NumeroActa"] = "900", ["Anio"] = "2026"
        });
        Assert.Equal(HttpStatusCode.OK, search.StatusCode);
        var matches = await search.Content.ReadAsStringAsync();
        Assert.Contains("Existe una coincidencia", matches);
        Assert.DoesNotContain("80000100", matches);
        Assert.DoesNotContain(Portal.PrivateName, matches);
        Assert.DoesNotContain("Edición ficticia", WebUtility.HtmlDecode(matches));

        var audit = await portal.AuditAsync();
        var entries = audit.Where(x => x is { Operacion: "MesaPartes.Validar", CodigoError: "SIN_EMISION_VERIFICABLE" }).ToArray();
        Assert.NotEmpty(entries);
        Assert.Contains(entries, entry => entry.ActorId is null);
        Assert.Contains(entries, entry => entry.ActorId is { Length: 20 });
        Assert.All(entries, entry =>
        {
            Assert.Equal(ResultadoAuditoria.Pendiente, entry.Resultado);
            Assert.Equal("MesaPartes", entry.Recurso);
            Assert.Null(entry.ExpedienteId);
            Assert.NotEqual(Guid.Empty, entry.CorrelationId);
        });
        Assert.Equal(entries.Length, entries.Select(entry => entry.CorrelationId).Distinct().Count());
    }

    [Fact]
    public async Task PublicDniShowsOnlyExistenceAndContinuesThroughAuthentication()
    {
        await using var portal = new Portal();
        await portal.InitializeAsync();
        using var browser = portal.Client();
        const string start = "/RegistroCivil/Buscar";
        const string post = "/RegistroCivil/ConsultarPartida";
        const string protectedSearch = "/RegistroCivil/BuscarAutenticada";
        const string targetDni = "80000100";
        var initial = WebUtility.HtmlDecode(await browser.GetStringAsync(start));
        Assert.Contains("Consultar partida", initial);
        Assert.Contains("Búsqueda avanzada", initial);
        Assert.DoesNotContain("ingresa un DNI de ocho dígitos", initial);
        var home = await browser.GetStringAsync("/");
        Assert.Contains("action=\"/RegistroCivil/ConsultarPartida\"", home);
        Assert.Contains("S/ 13.40", home);
        Assert.Contains("48 horas", home);
        Assert.DoesNotContain("data-cupos-disponibles", home);
        var fields = new Dictionary<string, string> { ["Tipo"] = "0", ["Dni"] = targetDni };
        using var unprotected = await Portal.PostAsync(browser, post, fields);
        Assert.Equal(HttpStatusCode.BadRequest, unprotected.StatusCode);
        fields["__RequestVerificationToken"] = Portal.Token(home);
        fields["DesdeInicio"] = "true";
        using var unseen = await Portal.PostAsync(browser, post, new(fields) { ["Dni"] = "87774444" });
        using var submitted = await Portal.PostAsync(browser, post, fields);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        Assert.True(submitted.Headers.CacheControl?.NoStore);
        Assert.Equal(HttpStatusCode.OK, unseen.StatusCode);
        var found = await submitted.Content.ReadAsStringAsync();
        var absent = await unseen.Content.ReadAsStringAsync();
        Assert.Contains("id=\"titulo-pasos\"", found);
        Assert.Contains("Partida encontrada", found);
        Assert.Contains("alert-success", found);
        Assert.Contains("Partida no encontrada", absent);
        Assert.Contains("alert-warning", absent);
        Assert.DoesNotContain("name=\"continuacion\"", absent);
        Assert.DoesNotContain(targetDni, found);
        Assert.DoesNotContain(Portal.PrivateName, found);
        Assert.DoesNotContain(portal.Record.ToString(), found, StringComparison.OrdinalIgnoreCase);
        Assert.False(submitted.Headers.TryGetValues("Set-Cookie", out var cookies) &&
            cookies.Any(c => c.StartsWith("MiPartida.ConsultaPendiente=")));
        using var invalid = await Portal.PostAsync(browser, post, new(fields) { ["Tipo"] = "999" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(targetDni, Portal.Field(await invalid.Content.ReadAsStringAsync(), "Dni"));
        using var query = await Portal.PostAsync(browser, post + "?Dni=" + targetDni, fields);
        Assert.Equal(HttpStatusCode.BadRequest, query.StatusCode);
        Assert.DoesNotContain(targetDni, await query.Content.ReadAsStringAsync());
        var continuationFields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(found), ["continuacion"] = Portal.Field(found, "continuacion")
        };
        using var tampered = await Portal.PostAsync(browser, "/RegistroCivil/IniciarSolicitud", new(continuationFields) { ["continuacion"] = "alterada" });
        Assert.Equal(HttpStatusCode.BadRequest, tampered.StatusCode);
        using var continued = await Portal.PostAsync(browser, "/RegistroCivil/IniciarSolicitud", continuationFields);
        Assert.Equal(HttpStatusCode.Redirect, continued.StatusCode);
        var location = Uri.UnescapeDataString(continued.Headers.Location!.OriginalString);
        Assert.Contains("/Cuenta/Login", location);
        Assert.Contains($"returnUrl={protectedSearch}", location, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(targetDni, location);
        var cookie = Assert.Single(continued.Headers.GetValues("Set-Cookie"), c => c.StartsWith("MiPartida.ConsultaPendiente="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(targetDni, cookie);
        using var denied = await browser.GetAsync(protectedSearch);
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);

        using var login = await portal.StartLoginAsync(browser, "80000001", LoginProfile.Ciudadano, protectedSearch);
        using var verified = await Portal.VerifyAsync(browser, await login.Content.ReadAsStringAsync(),
            portal.MailFor("80000001@example.test", IdentityChallengePurpose.Login));
        Assert.Equal(protectedSearch, verified.Headers.Location?.OriginalString);
        var prefilled = await browser.GetStringAsync(protectedSearch);
        Assert.Equal(targetDni, Portal.Field(prefilled, "Dni"));
        Assert.DoesNotContain(Portal.PrivateName, prefilled);
        Assert.DoesNotContain("name=\"seleccion\"", prefilled);
        Assert.DoesNotContain((await portal.AuditAsync()), row => row.CodigoError == "CONSULTA_REGISTRAL_AUTORIZADA");
        using var matches = await Portal.PostAsync(browser, protectedSearch, new()
        {
            ["__RequestVerificationToken"] = Portal.Token(prefilled), ["Tipo"] = "0",
            ["Dni"] = targetDni, ["AnioHecho"] = "2024"
        });
        Assert.Equal(HttpStatusCode.OK, matches.StatusCode);
        Assert.Contains(Portal.PrivateName, WebUtility.HtmlDecode(await matches.Content.ReadAsStringAsync()));
        Assert.DoesNotContain(targetDni, await browser.GetStringAsync(protectedSearch));
        await portal.WaitForAuditAsync(rows => rows.Any(x => x.CodigoError == "CONSULTA_RAPIDA"));
        Assert.All((await portal.AuditAsync()).Where(x => x.Operacion == "RegistroCivil.ConsultarPartida"), row =>
        {
            Assert.DoesNotContain(targetDni, $"{row.ActorId} {row.Recurso} {row.CodigoError}");
            Assert.DoesNotContain("87774444", $"{row.ActorId} {row.Recurso} {row.CodigoError}");
        });
    }

    [Fact]
    public async Task CitizenHeaderAndLegacyRequestRouteOpenTheProtectedSearchDirectly()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        using var citizen = await isolated.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var staff = await isolated.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        using var visitor = isolated.Client();
        const string search = "/RegistroCivil/BuscarAutenticada";
        const string legacy = "/RegistroCivil/Solicitar";
        const string publicSearch = "/RegistroCivil/Buscar";

        var home = await citizen.GetStringAsync("/RegistroCivil/BusquedaAvanzada");
        Assert.Matches("<a[^>]*href=\"/RegistroCivil/BuscarAutenticada\"[^>]*>(?:(?!</a>)[\\s\\S])*Solicitar partida[\\s\\S]*?</a>", home);
        Assert.Contains("name=\"NumeroActa\"", home);
        Assert.DoesNotContain("name=\"Dni\"", home);
        foreach (var path in new[] { search, legacy })
        {
            var form = await citizen.GetStringAsync(path);
            Assert.Contains($"action=\"{search}\"", form);
            Assert.Contains("name=\"Dni\"", form);
            Assert.Contains("name=\"AnioHecho\"", form);
            Assert.DoesNotContain("name=\"NumeroActa\"", form);
        }
        foreach (var client in new[] { visitor, staff })
        {
            var sinConsulta = await client.GetStringAsync(publicSearch);
            Assert.DoesNotContain("action=\"/RegistroCivil/IniciarSolicitud\"", sinConsulta);
            Assert.DoesNotMatch("<a[^>]*href=\"/RegistroCivil/BuscarAutenticada\"[^>]*>(?:(?!</a>)[\\s\\S])*Solicitar partida[\\s\\S]*?</a>", sinConsulta);
            using var denied = await client.GetAsync(legacy + "?Dni=80000100");
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            var redirect = Uri.UnescapeDataString(denied.Headers.Location!.OriginalString);
            Assert.Contains($"ReturnUrl={search}", redirect);
            Assert.DoesNotContain("80000100", redirect);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InformationalAssistantRespectsProfilesAndExistingRoutes(bool searchEnabled)
    {
        await using var portal = new Portal { FictionalCitizenSearch = searchEnabled };
        await portal.InitializeAsync();
        using var visitor = portal.Client();
        using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var worker = await portal.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        var visitorPage = Widget(await visitor.GetStringAsync("/"));
        var citizenPage = Widget(await citizen.GetStringAsync("/"));
        Assert.DoesNotContain("id=\"asistente-informativo\"", await worker.GetStringAsync("/"));

        Assert.Contains("S/ 13.40", visitorPage);
        Assert.Contains("48 horas consecutivas desde el pago confirmado", visitorPage);
        Assert.Contains("15 minutos", visitorPage);
        Assert.Contains("3 solicitudes activas", visitorPage);
        Assert.Contains("Registro Civil de la Municipalidad Provincial de Huamanga", visitorPage);
        Assert.Contains("href=\"/Cuenta/Login?profile=Ciudadano\"", visitorPage);
        Assert.DoesNotContain("href=\"/RegistroCivil/Seguimiento\"", visitorPage);
        Assert.Contains("href=\"/RegistroCivil/Seguimiento\"", citizenPage);
        Assert.Equal(searchEnabled, citizenPage.Contains("href=\"/RegistroCivil/BuscarAutenticada\"", StringComparison.Ordinal));
        Assert.DoesNotContain("<form", visitorPage);

        foreach (var route in new[] { "/Cuenta/Register", "/Cuenta/ForgotPassword", "/MesaPartes/Validar", "/RegistroCivil/Buscar" })
        {
            Assert.Contains($"href=\"{route}\"", visitorPage);
            using var destination = await visitor.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, destination.StatusCode);
        }
        using var withoutSession = await visitor.GetAsync("/RegistroCivil/Seguimiento");
        Assert.Equal("/Cuenta/Login", withoutSession.Headers.Location?.AbsolutePath);

        static string Widget(string html)
        {
            var match = Regex.Match(html, """<details id="asistente-informativo".*?</section>""", RegexOptions.Singleline);
            Assert.True(match.Success);
            return WebUtility.HtmlDecode(match.Value);
        }
    }

    [Fact]
    public async Task PortalNavigationUsesEffectiveCapabilitiesAcrossProfiles()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        await isolated.UpdateAdministratorAsync(async (users, user) =>
        {
            Assert.True((await users.AddToRoleAsync(user, PortalPolicies.Trabajador)).Succeeded);
            foreach (var capability in new[] { PortalPolicies.GestionarPersonal, PortalPolicies.SupervisarPlazos,
                PortalPolicies.ConsultarFinanzas, PortalPolicies.ConsultarIncidencias, PortalPolicies.ConsultarAuditoria,
                PortalPolicies.AutorizarDevolucionSat, PortalPolicies.ResolverImposibilidadEmision })
                Assert.True((await users.AddClaimAsync(user, new Claim(PortalPolicies.TipoPermiso, capability))).Succeeded);
        });

        using var visitor = isolated.Client();
        var publicPage = WebUtility.HtmlDecode(await visitor.GetStringAsync("/"));
        Assert.Contains("Consultar partida", publicPage);
        Assert.Contains("Verificar documento", publicPage);
        Assert.Contains("Acceso institucional", publicPage);
        Assert.DoesNotContain("id=\"menu-municipal\"", publicPage);
        Assert.DoesNotContain("data-unread-count", publicPage);

        using var worker = await isolated.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        using var signer = await isolated.SignInAsync("firmante-autorizado", LoginProfile.PersonalMunicipal);
        using var withoutGrant = await isolated.SignInAsync("firmante", LoginProfile.PersonalMunicipal);
        using var cashier = await isolated.SignInAsync("caja-sat", LoginProfile.PersonalMunicipal);
        using var admin = await isolated.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        var workerMenu = Menu(await worker.GetStringAsync("/RegistroCivil/Index"));
        Assert.Contains("Catálogo registral", workerMenu);
        Assert.Contains("aria-current=\"page\"", workerMenu);
        Assert.Contains("Reportes asignados", workerMenu);
        Assert.DoesNotContain("Atención pagada", workerMenu);
        Assert.Contains("Pendientes de firma", Menu(await signer.GetStringAsync("/")));
        Assert.DoesNotContain("Pendientes de firma", Menu(await withoutGrant.GetStringAsync("/")));
        Assert.Contains("Caja SAT simulada", Menu(await cashier.GetStringAsync("/")));
        Assert.DoesNotContain("Devoluciones SAT", Menu(await cashier.GetStringAsync("/")));
        var adminMenu = Menu(await admin.GetStringAsync("/"));
        foreach (var link in new[] { "Mesa de partes", "Personal y permisos", "Supervisión de plazos", "Evaluar devoluciones",
            "Evaluar imposibilidades", "Consulta de pagos", "Consulta de devoluciones", "Incidencias", "Bitácora" })
            Assert.Contains(link, adminMenu);
        Assert.DoesNotContain("Panel administrativo", adminMenu);
        Assert.DoesNotContain("Verificar documento", adminMenu);

        const string tareas = "/Home/TareasMunicipales";
        Assert.Equal(HttpStatusCode.Redirect, (await visitor.GetAsync(tareas)).StatusCode);
        using var citizen = await isolated.SignInAsync("80000001", LoginProfile.Ciudadano);
        Assert.Equal(HttpStatusCode.Redirect, (await citizen.GetAsync(tareas)).StatusCode);
        Assert.Contains("\"firma\"", await signer.GetStringAsync(tareas));
        Assert.DoesNotContain("\"firma\"", await withoutGrant.GetStringAsync(tareas));
        using var mesaSinAsignacion = await worker.GetFromJsonAsync<JsonDocument>(tareas);
        Assert.Empty(mesaSinAsignacion!.RootElement.GetProperty("bandejas").GetProperty("mesa").EnumerateArray());
        using var operador = await isolated.SignInAsync("operador", LoginProfile.PersonalMunicipal);
        var tareasAsignadas = await operador.GetStringAsync(tareas);
        using var mesaAsignada = JsonDocument.Parse(tareasAsignadas);
        Assert.Single(mesaAsignada.RootElement.GetProperty("bandejas").GetProperty("mesa").EnumerateArray());
        Assert.DoesNotContain(isolated.Request.ToString(), tareasAsignadas, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"atencion\"", await worker.GetStringAsync(tareas));
        Assert.Contains("\"imposibilidades\"", await admin.GetStringAsync(tareas));
        await isolated.UpdateAdministratorAsync(async (users, user) =>
        {
            Assert.True((await users.RemoveClaimAsync(user,
                new Claim(PortalPolicies.TipoPermiso, PortalPolicies.ResolverImposibilidadEmision))).Succeeded);
        });
        Assert.DoesNotContain("\"imposibilidades\"", await admin.GetStringAsync(tareas));

        await isolated.RevokeMaintenanceAsync();
        Assert.DoesNotContain("Catálogo registral", Menu(await worker.GetStringAsync("/")));
        using var denied = await worker.GetAsync("/RegistroCivil/Index");
        Assert.Equal("/Cuenta/AccesoDenegado", denied.Headers.Location?.AbsolutePath);

        using var invalidLogout = await worker.PostAsync("/Cuenta/Logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, invalidLogout.StatusCode);
        var page = await worker.GetStringAsync("/");
        using var logout = await Portal.PostAsync(worker, "/Cuenta/Logout", new() { ["__RequestVerificationToken"] = Portal.Token(page) });
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        using var protectedAfterLogout = await worker.GetAsync("/MesaPartes/Bandeja");
        Assert.Equal("/Cuenta/Login", protectedAfterLogout.Headers.Location?.AbsolutePath);

        static string Menu(string page) => WebUtility.HtmlDecode(
            Regex.Match(page, "<nav aria-label=\"Navegación municipal\">([\\s\\S]*?)</nav>").Groups[1].Value);
    }

    [Fact]
    public async Task PublicRegistrySearchKeepsMenusAndSessionsWithoutRenewingActivity()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        using var citizen = await isolated.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var municipal = await isolated.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        using var visitor = isolated.Client();
        const string ruta = "/RegistroCivil/Buscar";
        var anterior = isolated.MailFor("80000001@example.test", IdentityChallengePurpose.Login);

        for (var ronda = 0; ronda < 2; ronda++)
        {
            foreach (var (client, menu) in new[]
                { (citizen, "Mis trámites"), (municipal, "Catálogo registral"), (visitor, "Acceso ciudadano") })
            {
                using var get = await NavigateAsync(client, "/RegistroCivil/BusquedaAvanzada");
                Assert.Equal(HttpStatusCode.OK, get.StatusCode);
                var formulario = WebUtility.HtmlDecode(await get.Content.ReadAsStringAsync());
                Assert.Contains(menu, formulario);
                Assert.Contains("Año de inscripción", formulario);
                Assert.DoesNotContain("value=\"0\" id=\"Anio\"", formulario);
                using var post = await Portal.PostAsync(client, ruta, new()
                {
                    ["TipoActa"] = "0", ["NumeroActa"] = "900", ["Anio"] = "2026",
                    ["__RequestVerificationToken"] = Portal.Token(formulario)
                });
                var contenido = WebUtility.HtmlDecode(await post.Content.ReadAsStringAsync());
                Assert.Contains(menu, contenido);
                Assert.Contains("Existe una coincidencia en el índice público.", contenido);
                Assert.DoesNotContain(Portal.PrivateName, contenido);
                Assert.DoesNotContain("80000100", contenido);
            }
            Assert.Equal(HttpStatusCode.OK, (await citizen.GetAsync("/RegistroCivil/Seguimiento")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await municipal.GetAsync("/RegistroCivil/Index")).StatusCode);
            if (ronda == 0) isolated.Clock.Advance(TimeSpan.FromMinutes(29));
        }

        isolated.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal("/Cuenta/Login", (await municipal.GetAsync("/RegistroCivil/Index")).Headers.Location?.AbsolutePath);
        isolated.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal("/Cuenta/Login", (await citizen.GetAsync("/RegistroCivil/Seguimiento")).Headers.Location?.AbsolutePath);
        Assert.Equal(anterior, isolated.MailFor("80000001@example.test", IdentityChallengePurpose.Login));
    }

    [Fact]
    public async Task CatalogFiltersStaySelectedAndRequireLivePermission()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        using var maintainer = await isolated.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        using var citizen = await isolated.SignInAsync("80000001", LoginProfile.Ciudadano);
        const string ruta = "/RegistroCivil/Index?TipoActa=2&OriginalVigente=false&Suspendida=false";
        Assert.Equal(HttpStatusCode.Redirect, (await citizen.GetAsync(ruta)).StatusCode);
        var pagina = await maintainer.GetStringAsync(ruta);
        Assert.Contains("904 / 2026", pagina);
        Assert.DoesNotContain("900 / 2026", pagina);
        Assert.DoesNotContain("903 / 2026", pagina);
        Assert.Matches("<option[^>]*selected=\"selected\"[^>]*value=\"2\"|<option[^>]*value=\"2\"[^>]*selected=\"selected\"", pagina);
        isolated.Clock.Advance(TimeSpan.FromMinutes(29));
        using var fragmento = await NavigateAsync(maintainer, ruta + "&fragmento=true");
        Assert.Contains("904 / 2026", await fragmento.Content.ReadAsStringAsync());
        Assert.Contains("\"restante\":60", await maintainer.GetStringAsync("/Cuenta/EstadoSesion"));
        using var automatico = await NavigateAsync(maintainer, "/Home/TareasMunicipales");
        Assert.Equal(HttpStatusCode.OK, automatico.StatusCode);
        Assert.Contains("\"restante\":60", await maintainer.GetStringAsync("/Cuenta/EstadoSesion"));
        Assert.Equal(HttpStatusCode.BadRequest, (await maintainer.GetAsync(ruta + "&cursor=incorrecto")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await maintainer.GetAsync("/RegistroCivil/Index?TipoActa=500")).StatusCode);
        await isolated.RevokeMaintenanceAsync();
        Assert.Equal(HttpStatusCode.Redirect, (await maintainer.GetAsync(ruta + "&fragmento=true")).StatusCode);
    }

    [Fact]
    public async Task CitizenSelectionRequiresCurrentRecordVersionAndTheEnabledFictionalCatalog()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        using var citizen = await isolated.SignInAsync("80000001", LoginProfile.Ciudadano);
        var page = await Portal.PrepararSolicitudAsync(citizen, "80000100");
        var fields = Portal.Confirmacion(page);
        fields["__RequestVerificationToken"] = Portal.Token(page);
        await isolated.SuspendRecordAsync();
        var before = await isolated.CountRecordsAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await Portal.PostAsync(citizen, "/RegistroCivil/Solicitar", fields)).StatusCode);
        Assert.Equal(before, await isolated.CountRecordsAsync());

        await using var disabled = new Portal { FictionalCitizenSearch = false };
        await disabled.InitializeAsync();
        using var another = await disabled.SignInAsync("80000001", LoginProfile.Ciudadano);
        Assert.Equal(HttpStatusCode.NotFound, (await another.GetAsync("/RegistroCivil/BuscarAutenticada")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await another.GetAsync("/RegistroCivil/Buscar")).StatusCode);
        using var visitante = disabled.Client();
        var portada = await visitante.GetStringAsync("/");
        Assert.DoesNotContain("action=\"/RegistroCivil/ConsultarPartida\"", portada);
        var loginPublico = await visitante.GetStringAsync("/Cuenta/Login");
        using var consultaDeshabilitada = await Portal.PostAsync(visitante, "/RegistroCivil/ConsultarPartida", new()
        {
            ["__RequestVerificationToken"] = Portal.Token(loginPublico), ["Tipo"] = "0", ["Dni"] = "80000100"
        });
        Assert.Equal(HttpStatusCode.NotFound, consultaDeshabilitada.StatusCode);
    }

    [Fact]
    public async Task CitizenRequestNoticeAppearsInOwnInboxAfterSelectingARecord()
    {
        await using var isolated = new Portal();
        await isolated.InitializeAsync();
        using var owner = await isolated.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var other = await isolated.SignInAsync("80000002", LoginProfile.Ciudadano);
        var confirmation = await Portal.PrepararSolicitudAsync(owner, "80000100");
        var fields = Portal.Confirmacion(confirmation);
        fields["__RequestVerificationToken"] = Portal.Token(confirmation);
        using var requested = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(HttpStatusCode.Redirect, requested.StatusCode);
        using var repeat = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", fields);
        Assert.Equal(requested.Headers.Location, repeat.Headers.Location);
        var bandeja = WebUtility.HtmlDecode(await owner.GetStringAsync("/Notificaciones?leidos=false"));
        Assert.Contains("1 sin leer", bandeja);
        Assert.Contains("aria-label=\"Notificaciones, 1 sin leer\"", await owner.GetStringAsync("/"));
        Assert.Contains("aria-label=\"Notificaciones, 0 sin leer\"", await other.GetStringAsync("/"));
        isolated.Clock.Advance(TimeSpan.FromMinutes(10));
        using var opened = await NavigateAsync(owner, "/Notificaciones");
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        Assert.Contains("\"restante\":3000", await owner.GetStringAsync("/Cuenta/EstadoSesion"));
        var notice = Assert.Single(Regex.Matches(bandeja, "/Notificaciones/Detalle/([a-f0-9-]+)"));
        Assert.Contains("Tu solicitud se registró.", bandeja);
        Assert.DoesNotContain("Tu solicitud se registró.", await other.GetStringAsync("/Notificaciones"));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(notice.Value)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(notice.Value)).StatusCode);
    }

    [Fact]
    public async Task PublicRegistrySearchIsMinimalAndEnforcesThirtyQueriesPerIp()
    {
        var isolated = new Portal();
        try
        {
            await isolated.InitializeAsync();
            using var anonymous = isolated.Client();
            const string route = "/RegistroCivil/Buscar";
            var form = await Portal.ReadFormAsync(anonymous, route);
            var fields = new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Portal.Token(form), ["TipoActa"] = "0", ["NumeroActa"] = " 900 ", ["Anio"] = "2026"
            };
            string[] forbidden = [Portal.PrivateName, "80000100", isolated.Record.ToString(), "REF-PRIVADA", "Vigente"];
            using var visible = await Portal.PostAsync(anonymous, route, fields);
            var contents = await visible.Content.ReadAsStringAsync();
            Assert.Contains("Existe una coincidencia", contents);
            Assert.All(forbidden, value => Assert.DoesNotContain(value, contents));
            Assert.True(visible.Headers.CacheControl?.NoStore);
            foreach (var (type, number) in new[] { ("1", "903"), ("2", "904") })
            {
                fields["TipoActa"] = type;
                fields["NumeroActa"] = number;
                using var otherType = await Portal.PostAsync(anonymous, route, fields);
                Assert.Contains("Existe una coincidencia", await otherType.Content.ReadAsStringAsync());
            }
            fields["TipoActa"] = "0";
            fields["NumeroActa"] = "901";
            using var restricted = await Portal.PostAsync(anonymous, route, fields);
            Assert.Contains("No hay una coincidencia visible", await restricted.Content.ReadAsStringAsync());
            fields["NumeroActa"] = "902";
            using var absent = await Portal.PostAsync(anonymous, route, fields);
            Assert.Contains("No hay una coincidencia visible", await absent.Content.ReadAsStringAsync());
            fields["NumeroActa"] = "";
            using var invalid = await Portal.PostAsync(anonymous, route, fields);
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.DoesNotContain("Existe una coincidencia", await invalid.Content.ReadAsStringAsync());
            fields["NumeroActa"] = "900";
            for (var attempt = 6; attempt < 29; attempt++)
            {
                fields["Criterio"] = (attempt % 2).ToString();
                using var permitted = await Portal.PostAsync(anonymous, route, fields);
                Assert.Equal(HttpStatusCode.OK, permitted.StatusCode);
            }
            var rapida = new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = fields["__RequestVerificationToken"], ["Tipo"] = "0", ["Dni"] = "80000100"
            };
            using var last = await Portal.PostAsync(anonymous, "/RegistroCivil/ConsultarPartida", rapida);
            Assert.Equal(HttpStatusCode.OK, last.StatusCode);
            using var limited = await Portal.PostAsync(anonymous, route, fields);
            Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
            using var quickLimited = await Portal.PostAsync(anonymous, "/RegistroCivil/ConsultarPartida", rapida);
            Assert.Equal(HttpStatusCode.TooManyRequests, quickLimited.StatusCode);
            using var emission = await anonymous.GetAsync("/MesaPartes/Validar");
            Assert.Contains("No hay una emisión verificable", await emission.Content.ReadAsStringAsync());
        }
        finally
        {
            await isolated.DisposeAsync();
        }
    }

    [Fact]
    public async Task CatalogOriginalsRequireLiveExplicitGrantsAndBindDownloadsToTheAct()
    {
        var isolated = new Portal();
        try
        {
            await isolated.InitializeAsync();
            using var anonymous = isolated.Client();
            using var maintainer = await isolated.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
            using var reviewer = await isolated.SignInAsync("evaluador", LoginProfile.PersonalMunicipal);
            using var operatorClient = await isolated.SignInAsync("operador", LoginProfile.PersonalMunicipal);
            var route = $"/RegistroCivil/Originales/{isolated.Record}";
            using var denied = await anonymous.GetAsync(route);
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            using var deniedStaff = await operatorClient.GetAsync(route);
            Assert.Equal(HttpStatusCode.Redirect, deniedStaff.StatusCode);
            var form = await Portal.ReadFormAsync(maintainer, route);
            var uploadPath = $"/RegistroCivil/CargarOriginal/{isolated.Record}";
            var pdf = RegistryUniquenessSqlTests.DemoPdf("PRUEBA-HTTP");
            using (var invalid = await UploadAsync("no pdf"u8.ToArray()))
                Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            using (var missingToken = await UploadAsync(pdf, includeToken: false))
                Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
            using (var uploaded = await UploadAsync(pdf))
                Assert.Equal(HttpStatusCode.Redirect, uploaded.StatusCode);
            var original = await isolated.GetOriginalAsync();
            Assert.Null(original.Apto);
            var download = $"/RegistroCivil/LeerOriginal/{isolated.Record}?originalId={original.Id}";
            using (var content = await maintainer.GetAsync(download))
            {
                Assert.Equal(HttpStatusCode.OK, content.StatusCode);
                Assert.Equal("attachment", content.Content.Headers.ContentDisposition?.DispositionType);
                Assert.Equal(pdf, await content.Content.ReadAsByteArrayAsync());
            }
            using var mismatched = await maintainer.GetAsync($"/RegistroCivil/LeerOriginal/{Guid.NewGuid()}?originalId={original.Id}");
            Assert.Equal(HttpStatusCode.NotFound, mismatched.StatusCode);
            var reviewPath = $"/RegistroCivil/EvaluarOriginal/{isolated.Record}";
            var reviewForm = await Portal.ReadFormAsync(reviewer, route);
            var fields = new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Portal.Token(form), ["originalId"] = original.Id.ToString(),
                ["revision"] = original.Revision.ToString(), ["decision"] = "VerificarApto"
            };
            using (var deniedReview = await Portal.PostAsync(maintainer, reviewPath, fields))
                Assert.Equal(HttpStatusCode.Redirect, deniedReview.StatusCode);
            Assert.Null((await isolated.GetOriginalAsync()).Apto);
            fields["__RequestVerificationToken"] = Portal.Token(reviewForm);
            using (var reviewed = await Portal.PostAsync(reviewer, reviewPath, fields))
                Assert.Equal(HttpStatusCode.Redirect, reviewed.StatusCode);
            Assert.True((await isolated.GetOriginalAsync()).Apto);
            using (var stale = await Portal.PostAsync(reviewer, reviewPath, fields))
                Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            await isolated.RevokeAptitudeAsync();
            fields["revision"] = (await isolated.GetOriginalAsync()).Revision.ToString();
            fields["decision"] = "Observar";
            fields["motivo"] = "Observación ficticia";
            using (var revoked = await Portal.PostAsync(reviewer, reviewPath, fields))
                Assert.Equal(HttpStatusCode.Redirect, revoked.StatusCode);
            Assert.True((await isolated.GetOriginalAsync()).Apto);
            await File.WriteAllTextAsync(Path.Combine(isolated.RegistryFolder, $"{original.Referencia:N}.pdf"), "archivo alterado");
            using (var tampered = await maintainer.GetAsync(download))
                Assert.Equal(HttpStatusCode.ServiceUnavailable, tampered.StatusCode);
            await isolated.WaitForAuditAsync(rows => rows.Any(row => row.Operacion == "RegistroCivil.LeerOriginal" &&
                row.CodigoError == "ORIGINAL_NO_DISPONIBLE" && row.Resultado == ResultadoAuditoria.Error));

            async Task<HttpResponseMessage> UploadAsync(byte[] bytes, bool includeToken = true)
            {
                using var data = new MultipartFormDataContent();
                data.Add(new ByteArrayContent(bytes), "archivo", "fixture.pdf");
                data.Add(new StringContent("Fixture privada"), "origen");
                if (includeToken)
                    data.Add(new StringContent(Portal.Token(form)), "__RequestVerificationToken");
                return await maintainer.PostAsync(uploadPath, data);
            }
        }
        finally
        {
            await isolated.DisposeAsync();
        }
    }

    [Fact]
    public async Task FailedAuditPreservesDenialAndEmitsCorrelatedDiagnostic()
    {
        using var visitor = portal.Client();
        var initial = await portal.CountRecordsAsync();
        portal.FailNextAudit();
        using var response = await visitor.GetAsync("/RegistroCivil/Create");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(initial, await portal.CountRecordsAsync());
        await portal.WaitForDiagnosticAsync("Fallo de auditoría de RegistroCivil.Create");
        var diagnostic = Assert.Single(portal.Diagnostics, line => line.StartsWith("Fallo de auditoría de RegistroCivil.Create", StringComparison.Ordinal));
        Assert.Matches(@"Correlación [0-9a-f-]{36}", diagnostic);
        Assert.DoesNotContain("fixture sensible", diagnostic);
    }

    [Fact]
    public async Task CitizenRegistrationRequiresMatchingFixtureAndConfirmationBeforeOtp()
    {
        using var browser = portal.Client();
        const string dni = "99999991";
        const string email = "alta@example.test";
        var form = await Portal.ReadFormAsync(browser, "/Cuenta/Register");
        var registration = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(form), ["Dni"] = dni, ["FechaEmision"] = "2020-01-16",
            ["Email"] = email, ["NombreCompleto"] = "Persona ficticia", ["Password"] = Portal.Password,
            ["ConfirmPassword"] = Portal.Password, ["Role"] = ApplicationRoles.Administrador
        };
        using (var invalid = await Portal.PostAsync(browser, "/Cuenta/Register", registration))
            Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.ConfirmEmail));
        registration["FechaEmision"] = "2020-01-15";
        registration["Dni"] = "99999999";
        using (var unknown = await Portal.PostAsync(browser, "/Cuenta/Register", registration))
            Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        registration["Dni"] = dni;
        registration["Password"] = registration["ConfirmPassword"] = "corta!234";
        using (var weak = await Portal.PostAsync(browser, "/Cuenta/Register", registration))
            Assert.Equal(HttpStatusCode.OK, weak.StatusCode);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.ConfirmEmail));
        registration["Password"] = registration["ConfirmPassword"] = Portal.Password;
        using (var created = await Portal.PostAsync(browser, "/Cuenta/Register", registration))
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.Equal([ApplicationRoles.Ciudadano], await portal.RolesOfAsync(dni));

        using var pending = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
        Assert.Contains("No se pudo validar", WebUtility.HtmlDecode(await pending.Content.ReadAsStringAsync()));
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.Login));

        var link = portal.MailFor(email, IdentityChallengePurpose.ConfirmEmail);
        using var otherBrowser = portal.Client();
        using var bad = await PostLinkAsync(otherBrowser, link, altered: true);
        Assert.Equal(HttpStatusCode.Redirect, bad.StatusCode);
        Assert.False(await portal.EmailConfirmedAsync(dni));
        using var confirmed = await PostLinkAsync(otherBrowser, link);
        Assert.Equal(HttpStatusCode.Redirect, confirmed.StatusCode);
        Assert.False(confirmed.Headers.Contains("Set-Cookie"));
        Assert.True(await portal.EmailConfirmedAsync(dni));
        using var repeated = await PostLinkAsync(otherBrowser, link);
        Assert.Equal(confirmed.Headers.Location, repeated.Headers.Location);
        Assert.Contains(await portal.AuditAsync(), row => row.Operacion == "Cuenta.ConfirmEmail" &&
            row.Resultado == ResultadoAuditoria.Rechazo);

        using var institutional = await portal.StartLoginAsync(browser, dni, LoginProfile.PersonalMunicipal);
        Assert.Equal(HttpStatusCode.OK, institutional.StatusCode);
    }

    [Fact]
    public async Task OtpRequiresAValidPostPreservesLocalReturnAndAllowsOnlyOneConsumption()
    {
        using var browser = portal.Client();
        const string dni = "80000004";
        using var first = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano, "https://example.test/external");
        var page = await first.Content.ReadAsStringAsync();
        var code = portal.MailFor(dni + "@example.test", IdentityChallengePurpose.Login);
        Assert.Matches("^[0-9]{6}$", code);
        Assert.False(first.Headers.Contains("Set-Cookie"));
        using var protectedPage = await browser.GetAsync("/RegistroCivil/Solicitar");
        Assert.Equal("/Cuenta/Login", protectedPage.Headers.Location?.AbsolutePath);
        using var legacy = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            BaseAddress = browser.BaseAddress
        };
        legacy.DefaultRequestHeaders.Add("Cookie", await portal.LegacyCookieAsync(dni));
        using var legacyDenied = await legacy.GetAsync("/RegistroCivil/Solicitar");
        Assert.Equal(HttpStatusCode.Redirect, legacyDenied.StatusCode);
        Assert.Contains(legacyDenied.Headers.Location?.AbsolutePath, new[] { "/Cuenta/Login", "/Cuenta/AccesoDenegado" });
        using var noAntiforgery = await Portal.PostAsync(browser, "/Cuenta/VerifyCode",
            new() { ["Context"] = Portal.Field(page, "Context"), ["Code"] = code });
        Assert.Equal(HttpStatusCode.BadRequest, noAntiforgery.StatusCode);

        using var second = portal.Client();
        using var parallel = await portal.StartLoginAsync(second, dni, LoginProfile.Ciudadano, "/RegistroCivil/Solicitar");
        var parallelPage = await parallel.Content.ReadAsStringAsync();
        Assert.Equal(code, portal.MailFor(dni + "@example.test", IdentityChallengePurpose.Login));
        using var rejectedResend = await ResendCodeAsync(second, parallelPage);
        Assert.Equal(code, portal.MailFor(dni + "@example.test", IdentityChallengePurpose.Login));
        using var success = await Portal.VerifyAsync(second, parallelPage, code);
        Assert.Equal("/RegistroCivil/Solicitar", success.Headers.Location?.OriginalString);
        using var replay = await Portal.VerifyAsync(browser, page, code);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.False(replay.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task OtpExpiryRotationAndUncertainDeliveryPreserveAttemptBudget()
    {
        using var browser = portal.Client();
        const string dni = "80000005";
        var email = dni + "@example.test";
        portal.FailNextMail();
        using var initial = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
        var page = await initial.Content.ReadAsStringAsync();
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.Login));
        using var early = await ResendCodeAsync(browser, page);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.Login));
        portal.Clock.Advance(TimeSpan.FromSeconds(60));
        using var resend = await ResendCodeAsync(browser, page);
        page = await resend.Content.ReadAsStringAsync();
        var previous = portal.MailFor(email, IdentityChallengePurpose.Login);
        portal.Clock.Advance(TimeSpan.FromMinutes(5));
        using var expired = await Portal.VerifyAsync(browser, page, previous);
        Assert.Equal(HttpStatusCode.OK, expired.StatusCode);
        using var newPasswordCheck = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
        using var replacement = await ResendCodeAsync(browser, await newPasswordCheck.Content.ReadAsStringAsync());
        page = await replacement.Content.ReadAsStringAsync();
        var current = portal.MailFor(email, IdentityChallengePurpose.Login);
        Assert.NotEqual(previous, current);
        for (var index = 0; index < 5; index++)
        {
            using var wrong = await Portal.VerifyAsync(browser, page, previous);
            Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
        }
        using var exhausted = await Portal.VerifyAsync(browser, page, current);
        Assert.Equal(HttpStatusCode.OK, exhausted.StatusCode);
        using var again = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
        Assert.Contains("No se pudo validar", WebUtility.HtmlDecode(await again.Content.ReadAsStringAsync()));
        portal.Clock.Advance(TimeSpan.FromSeconds(899));
        using var stillBlocked = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
        Assert.Contains("No se pudo validar", WebUtility.HtmlDecode(await stillBlocked.Content.ReadAsStringAsync()));
        portal.Clock.Advance(TimeSpan.FromSeconds(1));
        using var oldContext = await ResendCodeAsync(browser, page);
        Assert.Equal(current, portal.MailFor(email, IdentityChallengePurpose.Login));
        using var invalidPassword = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano, password: "Incorrecta!123");
        Assert.Contains("No se pudo validar", WebUtility.HtmlDecode(await invalidPassword.Content.ReadAsStringAsync()));
        using var reopened = await portal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
        var reopenedPage = await reopened.Content.ReadAsStringAsync();
        Assert.NotEqual(Portal.Field(page, "Context"), Portal.Field(reopenedPage, "Context"));
        using var successful = await Portal.VerifyAsync(browser, reopenedPage, portal.MailFor(email, IdentityChallengePurpose.Login));
        Assert.Equal(HttpStatusCode.Redirect, successful.StatusCode);
        var audit = await portal.AuditAsync();
        var mail = Assert.Single(audit, row => row.Operacion == "M06.Login" && row.CodigoError == "SMTP_ENTREGA_INCIERTA");
        Assert.Contains(audit, row => row.CorrelationId == mail.CorrelationId && row.Operacion == "Cuenta.Login" &&
            row.Resultado == ResultadoAuditoria.Pendiente);
        Assert.All(audit, row => Assert.DoesNotContain(current, $"{row.Operacion} {row.ActorId} {row.Recurso} {row.CodigoError}"));
    }

    [Fact]
    public async Task PasswordRecoveryUsesGenericResponseAndRevokesCookieOnNextProtectedRequest()
    {
        const string dni = "80000006";
        var email = dni + "@example.test";
        using var prior = await portal.SignInAsync(dni, LoginProfile.Ciudadano);
        using var formBrowser = portal.Client();
        var form = await Portal.ReadFormAsync(formBrowser, "/Cuenta/ForgotPassword");
        var fields = new Dictionary<string, string> { ["__RequestVerificationToken"] = Portal.Token(form), ["Email"] = email };
        portal.FailNextMail();
        using var unsuccessful = await portal.PostPublicMailAsync(formBrowser, "/Cuenta/ForgotPassword", fields);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.ResetPassword));
        using var stillValid = await prior.GetAsync("/RegistroCivil/Seguimiento");
        Assert.Equal(HttpStatusCode.OK, stillValid.StatusCode);
        var tracking = WebUtility.HtmlDecode(await stillValid.Content.ReadAsStringAsync());
        Assert.Contains("aria-current=\"page\"", tracking);
        Assert.DoesNotContain("<table", tracking);
        Assert.DoesNotContain(portal.Request.ToString(), tracking);
        using var beforeInterval = await portal.PostPublicMailAsync(formBrowser, "/Cuenta/ForgotPassword", fields);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.ResetPassword));
        portal.Clock.Advance(TimeSpan.FromSeconds(60));
        using var requested = await portal.PostPublicMailAsync(formBrowser, "/Cuenta/ForgotPassword", fields);
        fields["Email"] = "ausente@example.test";
        using var absent = await portal.PostPublicMailAsync(formBrowser, "/Cuenta/ForgotPassword", fields);
        Assert.Equal(await requested.Content.ReadAsStringAsync(), await absent.Content.ReadAsStringAsync());
        Assert.False(portal.HasMail(fields["Email"], IdentityChallengePurpose.ResetPassword));

        var expiredLink = portal.MailFor(email, IdentityChallengePurpose.ResetPassword);
        portal.Clock.Advance(TimeSpan.FromMinutes(30));
        using var expired = await PostLinkAsync(formBrowser, expiredLink, password: "ExpiradaFicticia!345");
        Assert.Contains("No se pudo actualizar", WebUtility.HtmlDecode(await expired.Content.ReadAsStringAsync()));
        using var stillAuthorized = await prior.GetAsync("/RegistroCivil/Seguimiento");
        Assert.Equal(HttpStatusCode.OK, stillAuthorized.StatusCode);
        fields["Email"] = email;
        using var reissued = await portal.PostPublicMailAsync(formBrowser, "/Cuenta/ForgotPassword", fields);
        var link = portal.MailFor(email, IdentityChallengePurpose.ResetPassword);
        Assert.NotEqual(expiredLink, link);
        const string newPassword = "OtraFicticia!345";
        using var weak = await PostLinkAsync(formBrowser, link, password: "debil!123");
        Assert.Equal(HttpStatusCode.OK, weak.StatusCode);
        using var changed = await PostLinkAsync(formBrowser, link, password: newPassword);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Contains("Tu contraseña quedó actualizada", WebUtility.HtmlDecode(await changed.Content.ReadAsStringAsync()));
        using var revoked = await prior.GetAsync("/RegistroCivil/Solicitar");
        Assert.Equal("/Cuenta/Login", revoked.Headers.Location?.AbsolutePath);
        using var reused = await PostLinkAsync(formBrowser, link, password: "CambioFicticio!456");
        Assert.Equal(HttpStatusCode.OK, reused.StatusCode);
        using var newLogin = await portal.StartLoginAsync(formBrowser, dni, LoginProfile.Ciudadano, password: newPassword);
        Assert.Contains("Código de verificación", WebUtility.HtmlDecode(await newLogin.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task ConfirmationFailureAndResendKeepGenericResponseAndRotateTheLink()
    {
        const string dni = "99999992";
        const string email = "alta-alternativa@example.test";
        using var browser = portal.Client();
        var form = await Portal.ReadFormAsync(browser, "/Cuenta/Register");
        portal.FailNextMail();
        using var created = await Portal.PostAsync(browser, "/Cuenta/Register", new()
        {
            ["__RequestVerificationToken"] = Portal.Token(form), ["Dni"] = dni, ["FechaEmision"] = "2021-02-16",
            ["Email"] = email, ["NombreCompleto"] = "Otra persona ficticia", ["Password"] = Portal.Password,
            ["ConfirmPassword"] = Portal.Password
        });
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.ConfirmEmail));
        Assert.False(await portal.EmailConfirmedAsync(dni));
        form = await Portal.ReadFormAsync(browser, "/Cuenta/ResendConfirmation");
        var request = new Dictionary<string, string> { ["__RequestVerificationToken"] = Portal.Token(form), ["Email"] = email };
        using var early = await portal.PostPublicMailAsync(browser, "/Cuenta/ResendConfirmation", request);
        Assert.False(portal.HasMail(email, IdentityChallengePurpose.ConfirmEmail));
        portal.Clock.Advance(TimeSpan.FromSeconds(60));
        using var first = await portal.PostPublicMailAsync(browser, "/Cuenta/ResendConfirmation", request);
        var replaced = portal.MailFor(email, IdentityChallengePurpose.ConfirmEmail);
        request["Email"] = "ausente@example.test";
        using var absent = await portal.PostPublicMailAsync(browser, "/Cuenta/ResendConfirmation", request);
        Assert.Equal(first.Headers.Location, absent.Headers.Location);
        request["Email"] = email;
        portal.Clock.Advance(TimeSpan.FromSeconds(60));
        using var second = await portal.PostPublicMailAsync(browser, "/Cuenta/ResendConfirmation", request);
        var expired = portal.MailFor(email, IdentityChallengePurpose.ConfirmEmail);
        Assert.NotEqual(replaced, expired);
        using var wrongPurpose = await PostLinkAsync(browser, expired.Replace("/ConfirmEmail", "/ResetPassword"),
            password: "NuevaFicticia!123");
        Assert.False(await portal.EmailConfirmedAsync(dni));
        using var old = await PostLinkAsync(browser, replaced);
        Assert.False(await portal.EmailConfirmedAsync(dni));

        portal.Clock.Advance(TimeSpan.FromHours(24));
        using var tooLate = await PostLinkAsync(browser, expired);
        Assert.False(await portal.EmailConfirmedAsync(dni));
    }

    [Fact]
    public async Task CitizenIdleBoundaryIgnoresAutomaticDeniedPublicAndStaticRequestsAndRequiresNewOtp()
    {
        var cookies = new CookieContainer();
        using var browser = await portal.SignInAsync("80000001", LoginProfile.Ciudadano, cookies);
        var original = cookies.GetCookieHeader(browser.BaseAddress!);
        portal.Clock.Advance(TimeSpan.FromSeconds(3599));
        using var automatic = await browser.GetAsync("/RegistroCivil/Alertas");
        Assert.Equal(HttpStatusCode.Redirect, automatic.StatusCode);
        Assert.StartsWith("/Notificaciones", automatic.Headers.Location!.OriginalString);
        using var unrelated = await NavigateAsync(browser, "/MesaPartes/Validar");
        Assert.Equal(HttpStatusCode.OK, unrelated.StatusCode);
        using var asset = await NavigateAsync(browser, "/fixture.css");
        Assert.Equal(HttpStatusCode.OK, asset.StatusCode);
        using var unauthorized = await NavigateAsync(browser, "/RegistroCivil/Seguimiento?Id=" + Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, unauthorized.StatusCode);
        portal.Clock.Advance(TimeSpan.FromSeconds(1));
        using var expired = await browser.GetAsync("/RegistroCivil/Alertas");
        Assert.Equal("/Cuenta/Login", expired.Headers.Location?.AbsolutePath);
        using var replay = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            BaseAddress = browser.BaseAddress
        };
        replay.DefaultRequestHeaders.Add("Cookie", original);
        using var denied = await NavigateAsync(replay, "/RegistroCivil/Alertas");
        Assert.Equal("/Cuenta/Login", denied.Headers.Location?.AbsolutePath);

        using var login = await portal.StartLoginAsync(browser, "80000001", LoginProfile.Ciudadano);
        using var beforeOtp = await browser.GetAsync("/RegistroCivil/Alertas");
        Assert.Equal("/Cuenta/Login", beforeOtp.Headers.Location?.AbsolutePath);
        using var verified = await Portal.VerifyAsync(browser, await login.Content.ReadAsStringAsync(),
            portal.MailFor("80000001@example.test", IdentityChallengePurpose.Login));
        Assert.Equal(HttpStatusCode.Redirect, verified.StatusCode);
        using var active = await browser.GetAsync("/RegistroCivil/Alertas");
        Assert.StartsWith("/Notificaciones", active.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task VirtualSatStatusNeverRenewsCookieOrCitizenActivityAndChecksOwnership()
    {
        await using var fixture = new Portal { CookieWindowForPolling = TimeSpan.FromMinutes(90) };
        await fixture.InitializeAsync();
        var solicitud = await fixture.CrearSolicitudVirtualAsync("80000001");
        var ruta = $"/PagosSat/EstadoVirtual/{solicitud}";
        using var browser = await fixture.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var otro = await fixture.SignInAsync("80000002", LoginProfile.Ciudadano);
        using var anonimo = fixture.Client();
        using var ajena = await otro.GetAsync(ruta);
        Assert.Equal(HttpStatusCode.NotFound, ajena.StatusCode);
        using var publica = await anonimo.GetAsync(ruta);
        Assert.Equal("/Cuenta/Login", publica.Headers.Location?.AbsolutePath);
        using var constancia = await browser.GetAsync($"/PagosSat/Constancia/{solicitud}");
        Assert.Equal(HttpStatusCode.NotFound, constancia.StatusCode);
        using var falsificada = await Portal.PostAsync(browser, $"/PagosSat/Pagar/{solicitud}",
            new Dictionary<string, string> { ["clave"] = Guid.NewGuid().ToString(), ["estado"] = "Pagada" });
        Assert.Equal(HttpStatusCode.BadRequest, falsificada.StatusCode);
        fixture.Clock.Advance(TimeSpan.FromMinutes(46));
        using var estado = await NavigateAsync(browser, ruta);
        Assert.Equal(HttpStatusCode.OK, estado.StatusCode);
        Assert.False(estado.Headers.Contains("Set-Cookie"));
        Assert.Contains("RESERVA_NO_VIGENTE", await estado.Content.ReadAsStringAsync());
        fixture.Clock.Advance(TimeSpan.FromMinutes(14));
        using var expirada = await browser.GetAsync(ruta);
        Assert.Equal("/Cuenta/Login", expirada.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task InteractiveCitizenActivityRenewsOnlyTheCurrentSession()
    {
        using var current = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
        using var sibling = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
        portal.Clock.Advance(TimeSpan.FromSeconds(3599));
        using var staff = await portal.SignInAsync("operador", LoginProfile.PersonalMunicipal);
        var simultaneous = await Task.WhenAll(NavigateAsync(current, "/RegistroCivil/Solicitar"),
            NavigateAsync(current, "/RegistroCivil/Solicitar"));
        foreach (var response in simultaneous)
        {
            using (response)
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        portal.Clock.Advance(TimeSpan.FromSeconds(1));
        using var eligible = await current.GetAsync("/RegistroCivil/Alertas");
        using var expired = await sibling.GetAsync("/RegistroCivil/Alertas");
        using var institutional = await staff.GetAsync("/MesaPartes/Bandeja");
        Assert.StartsWith("/Notificaciones", eligible.Headers.Location!.OriginalString);
        Assert.Equal("/Cuenta/Login", expired.Headers.Location?.AbsolutePath);
        Assert.Equal(HttpStatusCode.OK, institutional.StatusCode);
        portal.Clock.Advance(TimeSpan.FromSeconds(3599));
        using var expiredAfterRenewal = await current.GetAsync("/RegistroCivil/Alertas");
        Assert.Equal("/Cuenta/Login", expiredAfterRenewal.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task CitizenCookieKeepsItsIdleDeadlineAcrossHostRestarts()
    {
        var restarted = new Portal();
        try
        {
            await restarted.InitializeAsync();
            var cookies = new CookieContainer();
            using var initial = await restarted.SignInAsync("80000002", LoginProfile.Ciudadano, cookies);
            var original = cookies.GetCookieHeader(initial.BaseAddress!);
            restarted.Clock.Advance(TimeSpan.FromSeconds(3599));
            await restarted.RestartAsync();
            using var continued = restarted.Client(cookies);
            using var active = await continued.GetAsync("/RegistroCivil/Alertas");
            Assert.StartsWith("/Notificaciones", active.Headers.Location!.OriginalString);
            restarted.Clock.Advance(TimeSpan.FromSeconds(1));
            using var expired = await continued.GetAsync("/RegistroCivil/Alertas");
            Assert.Equal("/Cuenta/Login", expired.Headers.Location?.AbsolutePath);
            await restarted.RestartAsync();
            using var replay = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            {
                BaseAddress = restarted.Address
            };
            replay.DefaultRequestHeaders.Add("Cookie", original);
            using var denied = await replay.GetAsync("/RegistroCivil/Alertas");
            Assert.Equal("/Cuenta/Login", denied.Headers.Location?.AbsolutePath);
        }
        finally
        {
            await restarted.DisposeAsync();
        }
    }

    [Theory]
    [InlineData("/Cuenta/ForgotPassword", "80000001", "80000007")]
    [InlineData("/Cuenta/ResendConfirmation", "80000007", "80000001")]
    public async Task PublicMailResponsesFinishWhileSmtpIsHeldAndAreEquivalent(string route, string eligible, string ineligible)
    {
        using var browser = portal.Client();
        var form = await Portal.ReadFormAsync(browser, route);
        var operation = "M06." + route.Split('/')[^1];
        foreach (var outcome in new[] { IdentityMailResult.Accepted, IdentityMailResult.Failed, IdentityMailResult.Uncertain })
        {
            var baseline = (await portal.AuditAsync()).Where(row => row.Operacion == operation)
                .Select(row => row.CorrelationId).ToHashSet();
            var entering = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<IdentityMailResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            portal.ControlMail(async cancellation =>
            {
                entering.TrySetResult();
                return await release.Task.WaitAsync(cancellation);
            });
            var elapsed = new List<long>();
            try
            {
                var waiting = PostMeasuredAsync(eligible + "@example.test");
                await entering.Task.WaitAsync(TimeSpan.FromSeconds(5));
                using var eligibleResponse = await waiting.WaitAsync(TimeSpan.FromSeconds(3));
                foreach (var email in new[] { "sin-cuenta@example.test", ineligible + "@example.test", eligible + "@example.test" })
                {
                    using var other = await PostMeasuredAsync(email).WaitAsync(TimeSpan.FromSeconds(3));
                    Assert.Equal(eligibleResponse.StatusCode, other.StatusCode);
                    Assert.Equal(eligibleResponse.Headers.Location, other.Headers.Location);
                    Assert.Equal(eligibleResponse.Headers.CacheControl?.ToString(), other.Headers.CacheControl?.ToString());
                    Assert.False(eligibleResponse.Headers.Contains("Set-Cookie"));
                    Assert.False(other.Headers.Contains("Set-Cookie"));
                    Assert.Equal(eligibleResponse.Content.Headers.ContentType?.ToString(), other.Content.Headers.ContentType?.ToString());
                    Assert.Equal(await eligibleResponse.Content.ReadAsStringAsync(), await other.Content.ReadAsStringAsync());
                }
                Assert.False(release.Task.IsCompleted);
                output.WriteLine("{0} {1} — HTTP completado antes de liberar SMTP ({2} ms)", route, outcome, string.Join(", ", elapsed));
            }
            finally
            {
                release.TrySetResult(outcome);
                portal.ControlMail(null);
            }

            await portal.WaitForAuditAsync(rows => rows.Count(row => row.Operacion == operation) >= baseline.Count + 4);
            var rows = await portal.AuditAsync();
            var audit = rows.Where(row => row.Operacion == operation &&
                !baseline.Contains(row.CorrelationId)).ToArray();
            var expected = outcome switch
            {
                IdentityMailResult.Accepted => "SMTP_ACEPTADO",
                IdentityMailResult.Failed => "SMTP_RECHAZADO",
                _ => "SMTP_ENTREGA_INCIERTA"
            };
            Assert.Single(audit, row => row.CodigoError == expected);
            Assert.Equal(3, audit.Count(row => row.CodigoError == "ENVIO_OMITIDO"));
            var identityOperation = "Cuenta." + route.Split('/')[^1];
            Assert.All(audit, mail => Assert.Contains(rows, identity => identity.CorrelationId == mail.CorrelationId &&
                identity.Operacion == identityOperation && identity.Resultado == ResultadoAuditoria.Pendiente));
            portal.Clock.Advance(TimeSpan.FromSeconds(60));

            async Task<HttpResponseMessage> PostMeasuredAsync(string email)
            {
                var start = Stopwatch.StartNew();
                var response = await Portal.PostAsync(browser, route,
                    new() { ["__RequestVerificationToken"] = Portal.Token(form), ["Email"] = email });
                elapsed.Add(start.ElapsedMilliseconds);
                return response;
            }
        }
    }

    [Fact]
    public async Task IdentityAndMailAuditsCaptureDecisionsAndKeepSecretsOutEvenWhenAuditStorageFails()
    {
        var fixture = new Portal();
        try
        {
            await fixture.InitializeAsync();
            using var citizen = fixture.Client();
            using var visitor = fixture.Client();
            const string name = "Ficticia Marcador Auditoria";
            const string email = "marcador-auditoria@example.test";
            const string password = "MarcadorFicticio!754A";
            const string newPassword = "MarcadorRecuperado!963B";
            const string smtpUser = "smtp-marcador-ficticio";
            const string smtpPassword = "smtp-secreto-ficticio-audit";
            const string dni = "99999991";
            var form = await Portal.ReadFormAsync(citizen, "/Cuenta/Register");
            var fields = new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Portal.Token(form), ["Dni"] = dni, ["FechaEmision"] = "2020-01-01",
                ["Email"] = email, ["NombreCompleto"] = name, ["Password"] = password, ["ConfirmPassword"] = password
            };
            using var badRegistration = await Portal.PostAsync(citizen, "/Cuenta/Register", fields);
            Assert.Equal(HttpStatusCode.OK, badRegistration.StatusCode);
            fields["FechaEmision"] = "2020-01-15";
            using var registration = await Portal.PostAsync(citizen, "/Cuenta/Register", fields);
            Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
            var confirmation = fixture.MailFor(email, IdentityChallengePurpose.ConfirmEmail);
            using var invalidConfirmation = await PostLinkAsync(visitor, confirmation, altered: true);
            using var validConfirmation = await PostLinkAsync(visitor, confirmation);
            Assert.True(await fixture.EmailConfirmedAsync(dni));

            using var initial = await fixture.StartLoginAsync(citizen, dni, LoginProfile.Ciudadano, password: password);
            var initialPage = await initial.Content.ReadAsStringAsync();
            var firstCode = fixture.MailFor(email, IdentityChallengePurpose.Login);
            var wrong = firstCode == "000000" ? "111111" : "000000";
            fixture.FailNextAuditFor("Cuenta.VerifyCode");
            using var denied = await Portal.VerifyAsync(citizen, initialPage, wrong);
            Assert.False(denied.Headers.Contains("Set-Cookie"));
            using var stillDenied = await citizen.GetAsync("/RegistroCivil/Alertas");
            Assert.Equal("/Cuenta/Login", stillDenied.Headers.Location?.AbsolutePath);
            for (var attempt = 1; attempt < 5; attempt++)
            {
                using var invalid = await Portal.VerifyAsync(citizen, initialPage, wrong);
                Assert.False(invalid.Headers.Contains("Set-Cookie"));
            }
            fixture.Clock.Advance(TimeSpan.FromMinutes(15));
            using var retry = await fixture.StartLoginAsync(citizen, dni, LoginProfile.Ciudadano, password: password);
            var nextCode = fixture.MailFor(email, IdentityChallengePurpose.Login);
            using var signed = await Portal.VerifyAsync(citizen, await retry.Content.ReadAsStringAsync(), nextCode);
            Assert.Equal(HttpStatusCode.Redirect, signed.StatusCode);
            fixture.Clock.Advance(TimeSpan.FromMinutes(60));
            using var expired = await NavigateAsync(citizen, "/RegistroCivil/Alertas");
            Assert.Equal("/Cuenta/Login", expired.Headers.Location?.AbsolutePath);
            using var relogin = await fixture.StartLoginAsync(citizen, dni, LoginProfile.Ciudadano, password: password);
            var lastCode = fixture.MailFor(email, IdentityChallengePurpose.Login);
            using var signedAgain = await Portal.VerifyAsync(citizen, await relogin.Content.ReadAsStringAsync(), lastCode);
            Assert.Equal(HttpStatusCode.Redirect, signedAgain.StatusCode);

            form = await Portal.ReadFormAsync(visitor, "/Cuenta/ForgotPassword");
            fields = new() { ["__RequestVerificationToken"] = Portal.Token(form), ["Email"] = email };
            fixture.FailNextAuditFor("M06.ForgotPassword");
            using var requested = await Portal.PostAsync(visitor, "/Cuenta/ForgotPassword", fields);
            Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
            await fixture.WaitForDiagnosticAsync("Fallo de auditoría de M06.ForgotPassword");
            using var alertShortcut = await citizen.GetAsync("/RegistroCivil/Alertas");
            Assert.Equal(HttpStatusCode.Redirect, alertShortcut.StatusCode);
            Assert.Equal("/Notificaciones", alertShortcut.Headers.Location?.OriginalString);
            using var stillAuthorized = await citizen.GetAsync("/RegistroCivil/Seguimiento");
            Assert.Equal(HttpStatusCode.OK, stillAuthorized.StatusCode);
            var recovery = fixture.MailFor(email, IdentityChallengePurpose.ResetPassword);
            using var recovered = await PostLinkAsync(visitor, recovery, password: newPassword);
            using var revoked = await citizen.GetAsync("/RegistroCivil/Seguimiento");
            Assert.Equal("/Cuenta/Login", revoked.Headers.Location?.AbsolutePath);

            var smtp = new SmtpIdentityMail(Microsoft.Extensions.Options.Options.Create(new IdentityMailOptions
            {
                Enabled = true, Provider = "AuthorizedSmtp", Host = "127.0.0.1", Port = 1025,
                Sender = "sender@example.test", UserName = smtpUser, Password = smtpPassword
            }), fixture.CaptureLogger<SmtpIdentityMail>());
            Assert.Equal(IdentityMailResult.Failed, await smtp.SendAsync("destinatario-invalido",
                IdentityChallengePurpose.Login, newPassword, Guid.NewGuid(), default));

            var rows = await fixture.AuditAsync();
            foreach (var code in new[] { "ALTA_CREADA", "ALTA_RECHAZADA", "CORREO_CONFIRMADO", "ENLACE_RECHAZADO",
                "OTP_INICIADO", "OTP_RECHAZADO", "OTP_BLOQUEADO", "SESION_EMITIDA", "SESION_CIUDADANA_INACTIVA",
                "SOLICITUD_RECUPERACION", "CONTRASENA_RESTABLECIDA", "SESION_CIUDADANA_REVOCADA" })
                Assert.Contains(rows, row => row.CodigoError == code);
            Assert.Contains(fixture.Diagnostics, text => text.StartsWith("Fallo de auditoría de Cuenta.VerifyCode"));
            Assert.Contains(fixture.Diagnostics, text => text.StartsWith("M06 rechazado por el transporte"));
            Assert.All(rows.Where(row => row.Recurso == "M06" && row.CodigoError == "SMTP_ACEPTADO"), delivery =>
                Assert.Contains(rows, operation => operation.CorrelationId == delivery.CorrelationId && operation.Recurso == "Cuenta"));
            var captured = string.Join('\n', fixture.Diagnostics.Concat(rows.Select(row =>
                $"{row.Operacion} {row.Recurso} {row.ActorId} {row.CodigoError}")));
            foreach (var secret in new[] { password, newPassword, email, dni, name, smtpUser, smtpPassword,
                confirmation, recovery, new Uri(confirmation).Fragment[7..], new Uri(recovery).Fragment[7..],
                Portal.Field(initialPage, "Context") })
                Assert.False(captured.Contains(secret, StringComparison.Ordinal), "Se capturó un marcador reservado.");
            foreach (var otp in new[] { firstCode, nextCode, lastCode })
                Assert.False(Regex.IsMatch(captured, $@"(?<![a-zA-Z0-9]){otp}(?![a-zA-Z0-9])"), "Se capturó un OTP.");
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    private static async Task<HttpResponseMessage> NavigateAsync(HttpClient browser, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Sec-Fetch-Mode", "navigate");
        request.Headers.Add("Sec-Fetch-User", "?1");
        return await browser.SendAsync(request);
    }

    [MailpitFact]
    public async Task MailpitCapturesConfirmationOtpAndRecoveryFromTheHttpWorkflow()
    {
        var mailPortal = new Portal { UseMailpit = true };
        try
        {
            await mailPortal.InitializeAsync();
            using var browser = mailPortal.Client();
            using var inbox = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
            {
                BaseAddress = MailpitPruebas.Bandeja, Timeout = TimeSpan.FromSeconds(5)
            };
            const string dni = "99999991";
            var email = $"mailpit-{Guid.NewGuid():N}@example.test";
            var form = await Portal.ReadFormAsync(browser, "/Cuenta/Register");
            using var created = await Portal.PostAsync(browser, "/Cuenta/Register", new()
            {
                ["__RequestVerificationToken"] = Portal.Token(form), ["Dni"] = dni, ["FechaEmision"] = "2020-01-15",
                ["Email"] = email, ["NombreCompleto"] = "Persona ficticia", ["Password"] = Portal.Password,
                ["ConfirmPassword"] = Portal.Password
            });
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
            var confirmation = await CaptureAsync("Confirmación de correo");
            using var confirmed = await PostLinkAsync(browser, confirmation);
            Assert.True(await mailPortal.EmailConfirmedAsync(dni));

            using var passwordOnly = await mailPortal.StartLoginAsync(browser, dni, LoginProfile.Ciudadano);
            var code = await CaptureAsync("Código de acceso");
            Assert.Matches("^[0-9]{6}$", code);
            using var signedIn = await Portal.VerifyAsync(browser, await passwordOnly.Content.ReadAsStringAsync(), code);
            Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);

            using var recoveryBrowser = mailPortal.Client();
            form = await Portal.ReadFormAsync(recoveryBrowser, "/Cuenta/ForgotPassword");
            using var requested = await mailPortal.PostPublicMailAsync(recoveryBrowser, "/Cuenta/ForgotPassword", new()
            {
                ["__RequestVerificationToken"] = Portal.Token(form), ["Email"] = email
            });
            Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
            var recovery = await CaptureAsync("Recuperación de contraseña");
            using var reset = await PostLinkAsync(recoveryBrowser, recovery, password: "NuevaFicticia!456");
            Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
            using var revoked = await browser.GetAsync("/RegistroCivil/Solicitar");
            Assert.Equal("/Cuenta/Login", revoked.Headers.Location?.AbsolutePath);
            var audit = await mailPortal.AuditAsync();
            var delivered = audit.Where(row => row.Recurso == "M06" && row.CodigoError == "SMTP_ACEPTADO").ToArray();
            Assert.Equal(3, delivered.Length);
            Assert.All(delivered, row => Assert.Contains(audit,
                operation => operation.CorrelationId == row.CorrelationId && operation.Recurso == "Cuenta"));

            async Task<string> CaptureAsync(string subject)
            {
                using var summaries = await inbox.GetFromJsonAsync<JsonDocument>("/api/v1/messages");
                var match = Assert.Single(summaries!.RootElement.GetProperty("messages").EnumerateArray(), message =>
                    message.GetProperty("Subject").GetString() == $"MiPartida Digital · {subject}" &&
                    message.GetProperty("To").EnumerateArray().Any(recipient => recipient.GetProperty("Address").GetString() == email));
                var id = match.GetProperty("ID").GetString();
                using var capture = await inbox.GetFromJsonAsync<JsonDocument>($"/api/v1/message/{Uri.EscapeDataString(id!)}");
                var message = capture!.RootElement;
                var plain = message.GetProperty("Text").GetString()!.Trim();
                var html = message.GetProperty("HTML").GetString()!;
                Assert.Equal(0, match.GetProperty("Attachments").GetInt32());
                Assert.Contains("#115e59", html);
                Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
                if (subject == "Código de acceso")
                {
                    var otp = plain.Split('\n')[0].Trim();
                    Assert.Contains($">{otp}<", html);
                    Assert.Contains("32px", html);
                    Assert.Contains("No compartas", plain);
                    Assert.Contains("No compartas", html);
                    return otp;
                }
                else
                    Assert.Contains($"href=\"{WebUtility.HtmlEncode(plain)}\"", html);
                return plain;
            }
        }
        finally
        {
            await mailPortal.DisposeAsync();
        }
    }

    private sealed class MailpitFactAttribute : FactAttribute
    {
        public MailpitFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("PARTIDAS_RUN_MAILPIT_TEST") != "1")
                Skip = "Requiere una instancia temporal de Mailpit en loopback.";
        }
    }

    private static Task<HttpResponseMessage> ResendCodeAsync(HttpClient browser, string page) =>
        Portal.PostAsync(browser, "/Cuenta/ResendCode",
            new() { ["__RequestVerificationToken"] = Portal.Token(page), ["Context"] = Portal.Field(page, "Context") });

    private static async Task<HttpResponseMessage> PostLinkAsync(HttpClient browser, string link, bool altered = false,
        string? password = null)
    {
        var url = new Uri(link);
        var form = await Portal.ReadFormAsync(browser, url.AbsolutePath);
        var token = url.Fragment["#token=".Length..];
        var fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(form), ["Token"] = altered ? "altered" + token : token
        };
        if (password is not null)
        {
            fields["Password"] = password;
            fields["ConfirmPassword"] = password;
        }
        return await Portal.PostAsync(browser, url.AbsolutePath, fields);
    }

    public sealed class Portal : IAsyncLifetime
    {
        internal const string PrivateName = "Titular ficticio reservado";
        internal const string Password = "Ficticio!123";
        internal static readonly byte[] Version = [1, 2, 3, 4, 5, 6, 7, 8];
        // Los nombres por fixture aíslan los datos. Una raíz compartida permite reutilizar el proveedor de EF.
        private static readonly InMemoryDatabaseRoot DatabaseRoot = new();
        private WebApplication app = null!;
        private Uri address = null!;
        private readonly string database = Guid.NewGuid().ToString();
        private readonly IDataProtectionProvider keyRing = new EphemeralDataProtectionProvider();
        private readonly Assignments assignments = new();
        private readonly AuditInterceptor auditInterceptor = new();
        private readonly DiagnosticProvider diagnostics = new();
        private readonly Mailbox mailbox = new();
        internal TestClock Clock { get; } = new();
        internal bool UseMailpit { get; init; }
        internal bool FictionalCitizenSearch { get; init; } = true;
        internal TimeSpan? CookieWindowForPolling { get; init; }
        internal string? LocalDbConnection { get; init; }
        internal Uri Address => address;

        internal Guid Request { get; } = Guid.NewGuid();
        internal Guid Expired { get; } = Guid.NewGuid();
        internal Guid Unassigned { get; } = Guid.NewGuid();
        internal Guid Record { get; init; } = Guid.NewGuid();
        internal Guid Correction { get; } = Guid.NewGuid();
        internal string RegistryFolder { get; } = Path.Combine(Path.GetTempPath(), $"PartidasWeb-RegistryHttp-{Guid.NewGuid():N}");
        internal void FailNextAudit() => auditInterceptor.FailNext = true;
        internal void FailNextAuditFor(string operation) => auditInterceptor.FailOperation = operation;
        internal IEnumerable<string> Diagnostics => diagnostics.Captured;
        internal ILogger<T> CaptureLogger<T>() => app.Services.GetRequiredService<ILogger<T>>();
        internal void FailNextCatalogSave() => auditInterceptor.FailCatalog = true;

        public Task InitializeAsync() => StartAsync(seed: true);

        internal Task InitializeWithExistingDataAsync() => StartAsync(seed: false);

        internal async Task RestartAsync()
        {
            await app.DisposeAsync();
            await StartAsync(seed: false);
        }

        private async Task StartAsync(bool seed)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ApplicationName = typeof(RegistroCivilController).Assembly.GetName().Name,
                EnvironmentName = "Development"
            });
            builder.Logging.ClearProviders();
            builder.Logging.AddProvider(diagnostics);
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            if (LocalDbConnection is { } connection)
            {
                builder.Services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(connection,
                    sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")));
                builder.Services.AddDbContext<AuditoriaDbContext>(options => options.UseSqlServer(connection).AddInterceptors(auditInterceptor));
            }
            else
            {
                builder.Services.AddDbContext<IdentityDbContext>(options => options.UseInMemoryDatabase(database + "-identity", DatabaseRoot));
                builder.Services.AddDbContext<AuditoriaDbContext>(options => options.UseInMemoryDatabase(database + "-business", DatabaseRoot).AddInterceptors(auditInterceptor));
            }
            builder.Services.AddSingleton(keyRing);
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["IdentityMail:Enabled"] = "true", ["IdentityMail:Provider"] = "Mailpit",
                ["IdentityMail:Host"] = "127.0.0.1", ["IdentityMail:Port"] = MailpitPruebas.PuertoSmtp.ToString(),
                ["IdentityMail:Sender"] = "demo@example.test", ["IdentityMail:PublicOrigin"] = "http://localhost"
            });
            builder.Services.AddV2Identity(builder.Configuration.GetSection(IdentityMailOptions.SectionName));
            if (CookieWindowForPolling is { } ventana)
                builder.Services.ConfigureApplicationCookie(options => { options.TimeProvider = Clock; options.ExpireTimeSpan = ventana; });
            if (!UseMailpit)
                builder.Services.AddSingleton<IIdentityMail>(mailbox);
            builder.Services.AddSingleton<TimeProvider>(Clock);
            builder.Services.AddPortalAccess();
            builder.Services.AddSingleton<IAssignedExpedientes>(assignments);
            builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, PortalAuthorizationResultHandler>();
            builder.Services.AddScoped<MvcWorkflowServices>();
            builder.Services.AddScoped<SolicitudesCiudadanas>();
            builder.Services.AddScoped<AvisosOperativos>();
            builder.Services.AddScoped<DestinatariosHitos>();
            builder.Services.AddSingleton(new AtencionDigitalOptions());
            builder.Services.AddScoped<AtencionPagadaService>();
            builder.Services.AddScoped<CertificacionSimulada>();
            builder.Services.AddSingleton<PdfEmisionSimulada>();
            builder.Services.AddSingleton(new CertificacionOptions());
            builder.Services.AddScoped<PagosSatV2>();
            builder.Services.AddScoped<DevolucionesSat>();
            builder.Services.AddScoped<ImposibilidadEmision>();
            builder.Services.AddScoped<ConsultasAdministrativas>();
            builder.Services.AddScoped<PersonalMunicipal>();
            builder.Services.AddScoped<SmtpIdentityMail>();
            builder.Services.AddScoped<ConstanciasFinancieras>();
            builder.Services.AddSingleton<RecibosSatSimulados>();
            builder.Configuration["RegistryCatalog:PrivateRoot"] = RegistryFolder;
            builder.Configuration["RegistryCatalog:FictionalCitizenSearch"] = FictionalCitizenSearch.ToString();
            builder.Services.AddRegistryCatalog(builder.Configuration);
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add<AuditActionFilter>();
                options.Filters.Add<CitizenSessionActivityFilter>();
            });

            app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseMiddleware<PortalAuditMiddleware>();
            app.UseRateLimiter();
            app.UseAuthorization();
            app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
            app.MapGet("/fixture.css", () => Results.Text("body {}", "text/css"));

            if (seed)
                await SeedAsync();
            await app.StartAsync();
            address = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
        }

        private async Task SeedAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in new[] { ApplicationRoles.Ciudadano, ApplicationRoles.OperadorMesaPartes, ApplicationRoles.Registrador, ApplicationRoles.Administrador, ApplicationRoles.CajeroSat })
                if (!await roles.RoleExistsAsync(role))
                    Assert.True((await roles.CreateAsync(new IdentityRole(role))).Succeeded);

            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await CreateUserAsync(users, "80000001", ApplicationRoles.Ciudadano, "80000001", new Claim("Dni", "80000001"));
            await CreateUserAsync(users, "80000002", ApplicationRoles.Ciudadano, "80000002", new Claim("Dni", "80000002"));
            await CreateUserAsync(users, "80000003", ApplicationRoles.Ciudadano, "80000003");
            await CreateUserAsync(users, "80000004", ApplicationRoles.Ciudadano, "80000004");
            await CreateUserAsync(users, "80000005", ApplicationRoles.Ciudadano, "80000005");
            await CreateUserAsync(users, "80000006", ApplicationRoles.Ciudadano, "80000006");
            await CreateUserAsync(users, "80000007", ApplicationRoles.Ciudadano, "80000007", confirmed: false);
            var worker = await CreateUserAsync(users, "operador", ApplicationRoles.OperadorMesaPartes);
            await CreateUserAsync(users, "mantenimiento", ApplicationRoles.OperadorMesaPartes, claim: new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoEscritura));
            var evaluator = await CreateUserAsync(users, "evaluador", ApplicationRoles.OperadorMesaPartes,
                claim: new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoLectura));
            Assert.True((await users.AddClaimAsync(evaluator, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoAptitud))).Succeeded);
            await CreateUserAsync(users, "firmante", ApplicationRoles.Registrador);
            await CreateUserAsync(users, "firmante-autorizado", ApplicationRoles.Registrador,
                claim: new Claim(PortalPolicies.TipoPermiso, PortalPolicies.FirmarEmisionSimulada));
            await CreateUserAsync(users, "administrador", ApplicationRoles.Administrador);
            await CreateUserAsync(users, "caja-sat", ApplicationRoles.CajeroSat, claim: new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CajaSatPago));
            await CreateUserAsync(users, "caja-sin-concesion", ApplicationRoles.CajeroSat);

            if (LocalDbConnection is not null)
                return;
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            db.Expedientes.AddRange(Expediente(Request, "ASIGNADO"), Expediente(Expired, "EXPIRADO"), Expediente(Unassigned, "SIN-VINCULO"),
                new Expediente { ExpedienteId = Correction, NumeroExpediente = "CORRECCION", CiudadanoId = "80000001", Estado = EstadoExpediente.Subsanacion },
                new Expediente { NumeroExpediente = "SIN-VINCULO-CIUDADANO", CiudadanoId = "80000003" });
            var acta = new ActaRegistral
            {
                ActaRegistralId = Record, ExpedienteId = Request, NumeroActa = "900", Anio = 2026, TitularPrincipal = PrivateName,
                AnioHecho = 2024, DniTitularPrincipal = "80000100", RowVersion = Version, OcrEstado = EstadoOcr.Validado, VisibleEnConsulta = true,
                DocumentoFuenteHash = new string('0', 64), DocumentoFuenteRef = "fixture"
            };
            db.ActasRegistrales.Add(acta);
            VincularTitular(db, acta);
            db.ActasRegistrales.AddRange(
                new ActaRegistral { NumeroActa = "901", Anio = 2026, TitularPrincipal = "Fixture restringida" },
                new ActaRegistral { TipoActa = TipoActa.Matrimonio, NumeroActa = "903", Anio = 2026,
                    TitularPrincipal = "Fixture matrimonial", VisibleEnConsulta = true },
                new ActaRegistral { TipoActa = TipoActa.Defuncion, NumeroActa = "904", Anio = 2026,
                    TitularPrincipal = "Fixture defunción", VisibleEnConsulta = true });
            await db.SaveChangesAsync();
            assignments.Values.Add((worker.Id, Request, DateTimeOffset.UtcNow.AddHours(1)));
            assignments.Values.Add((worker.Id, Expired, DateTimeOffset.UtcNow.AddHours(-1)));
        }

        public async Task DisposeAsync()
        {
            if (app is not null)
                await app.DisposeAsync();
            if (Directory.Exists(RegistryFolder))
            {
                foreach (var file in Directory.EnumerateFiles(RegistryFolder))
                    File.Delete(file);
                Directory.Delete(RegistryFolder);
            }
        }

        internal async Task<OriginalDigital> GetOriginalAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().OriginalesDigitales.AsNoTracking().SingleAsync();
        }

        internal async Task RevokeAptitudeAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByNameAsync("evaluador"))!;
            Assert.True((await users.RemoveClaimAsync(user, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoAptitud))).Succeeded);
        }

        internal HttpClient Client(CookieContainer? cookies = null) =>
            new(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = cookies ?? new() }) { BaseAddress = address };

        internal async Task<Guid> CrearSolicitudVirtualAsync(string usuario)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var owner = (await users.FindByNameAsync(usuario))!;
            var result = await scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>()
                .CrearAsync(owner.Id, Record, Guid.NewGuid(), true, default);
            return result.ExpedienteId!.Value;
        }

        internal async Task MarcarSolicitudHistoricaAsync(Guid id)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var solicitud = await db.SolicitudesCiudadanas.SingleAsync(x => x.ExpedienteId == id);
            solicitud.PagoVirtual = false;
            await db.SaveChangesAsync();
        }

        internal async Task<HttpClient> SignInAsync(string username, LoginProfile profile, CookieContainer? cookies = null)
        {
            var client = Client(cookies);
            using var response = await StartLoginAsync(client, username, profile);
            if (profile == LoginProfile.Ciudadano)
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var otp = await response.Content.ReadAsStringAsync();
                using var verified = await VerifyAsync(client, otp, MailFor(username + "@example.test", IdentityChallengePurpose.Login));
                Assert.Equal(HttpStatusCode.Redirect, verified.StatusCode);
                return client;
            }
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }

        internal async Task<HttpResponseMessage> StartLoginAsync(HttpClient client, string username,
            LoginProfile profile, string? returnUrl = null, string password = Password)
        {
            var login = await ReadFormAsync(client, $"/Cuenta/Login?profile={profile}");
            return await PostAsync(client, "/Cuenta/Login", new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(login), ["UserName"] = username, ["Password"] = password,
                ["Profile"] = profile.ToString(), ["ReturnUrl"] = returnUrl ?? ""
            });
        }

        internal string MailFor(string recipient, IdentityChallengePurpose purpose) => mailbox.Messages[(recipient, purpose)];
        internal bool HasMail(string recipient, IdentityChallengePurpose purpose) => mailbox.Messages.ContainsKey((recipient, purpose));
        internal async Task<bool> NotificarCambioCorreoAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<CitizenAccountChanges>().NotifyPreviousAsync(default);
        }
        internal async Task<HttpClient> SignInConCorreoAsync(string usuario, string correo, string clave)
        {
            var client = Client();
            using var response = await StartLoginAsync(client, usuario, LoginProfile.Ciudadano, password: clave);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var verified = await VerifyAsync(client, await response.Content.ReadAsStringAsync(),
                MailFor(correo, IdentityChallengePurpose.Login));
            Assert.Equal(HttpStatusCode.Redirect, verified.StatusCode);
            return client;
        }
        internal void FailNextMail() => mailbox.NextResult = IdentityMailResult.Uncertain;
        internal void ControlMail(Func<CancellationToken, Task<IdentityMailResult>>? send) => mailbox.ControlledSend = send;

        internal async Task<IList<string>> RolesOfAsync(string username)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            return await users.GetRolesAsync((await users.FindByNameAsync(username))!);
        }

        internal async Task<bool> EmailConfirmedAsync(string username)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            return (await users.FindByNameAsync(username))!.EmailConfirmed;
        }

        internal async Task<string> LegacyCookieAsync(string username)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var factory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();
            var options = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get(IdentityConstants.ApplicationScheme);
            var principal = await factory.CreateAsync((await users.FindByNameAsync(username))!);
            var ticket = new AuthenticationTicket(principal, new AuthenticationProperties
            {
                IssuedUtc = DateTimeOffset.UtcNow.AddMinutes(-1), ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(10)
            }, IdentityConstants.ApplicationScheme);
            return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
        }

        internal static Task<HttpResponseMessage> VerifyAsync(HttpClient client, string page, string code) =>
            PostAsync(client, "/Cuenta/VerifyCode", new() { ["__RequestVerificationToken"] = Token(page), ["Context"] = Field(page, "Context"), ["Code"] = code });

        internal static async Task<string> ReadFormAsync(HttpClient client, string path) => await client.GetStringAsync(path);

        internal static string Token(string page) => Field(page, "__RequestVerificationToken");

        internal static Dictionary<string, string> Confirmacion(string page) => new()
        {
            ["ActaId"] = Field(page, "ActaId"), ["Clave"] = Field(page, "Clave"),
            ["Seleccion"] = Field(page, "Seleccion"), ["Confirmada"] = "true"
        };

        internal static async Task<string> PrepararSolicitudAsync(HttpClient client, string dni, TipoActa tipo = TipoActa.Nacimiento)
        {
            var form = await client.GetStringAsync("/RegistroCivil/BuscarAutenticada");
            using var search = await PostAsync(client, "/RegistroCivil/BuscarAutenticada", new()
            {
                ["Tipo"] = ((int)tipo).ToString(), ["Dni"] = dni, ["AnioHecho"] = "2024",
                ["__RequestVerificationToken"] = Token(form)
            });
            Assert.Equal(HttpStatusCode.OK, search.StatusCode);
            var results = await search.Content.ReadAsStringAsync();
            using var selection = await PostAsync(client, "/RegistroCivil/SeleccionarActa", new()
            {
                ["seleccion"] = Field(results, "seleccion"), ["__RequestVerificationToken"] = Token(results)
            });
            Assert.Equal(HttpStatusCode.OK, selection.StatusCode);
            return WebUtility.HtmlDecode(await selection.Content.ReadAsStringAsync());
        }

        internal static string Field(string page, string field)
        {
            var match = Regex.Match(page, $"name=\"{Regex.Escape(field)}\"[^>]*value=\"([^\"]+)\"");
            Assert.True(match.Success);
            return WebUtility.HtmlDecode(match.Groups[1].Value);
        }

        internal static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, Dictionary<string, string> fields)
        {
            using var body = new FormUrlEncodedContent(fields);
            return await client.PostAsync(path, body);
        }

        internal async Task<(int, int)> CountRecordsAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            return (await db.ActasRegistrales.CountAsync(), await db.Expedientes.CountAsync());
        }

        internal async Task<Guid> AddOwnActAsync(string dni)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var acta = new ActaRegistral
            {
                TipoActa = TipoActa.Matrimonio, NumeroActa = "PROPIA-FICTICIA", Anio = 2026, AnioHecho = 2024,
                TitularPrincipal = "Titular ficticio", TitularSecundario = "Contrayente ficticio",
                DniTitularPrincipal = dni, VisibleEnConsulta = true
            };
            db.ActasRegistrales.Add(acta);
            VincularTitular(db, acta);
            await db.SaveChangesAsync();
            return acta.ActaRegistralId;
        }

        private static void VincularTitular(AuditoriaDbContext db, ActaRegistral acta)
        {
            var persona = new PersonaRegistral();
            db.ParticipantesRegistrales.Add(new ParticipanteRegistral
            {
                ActaRegistralId = acta.ActaRegistralId, Posicion = 1, Revision = 1,
                Rol = acta.TipoActa == TipoActa.Matrimonio ? RolParticipanteRegistral.Contrayente : RolParticipanteRegistral.Titular,
                NombreHistorico = acta.TitularPrincipal, Dni = acta.DniTitularPrincipal,
                Persona = persona, PersonaRegistralId = persona.Id
            });
        }

        internal async Task<bool> HasActaAsync(string number)
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().ActasRegistrales.AnyAsync(x => x.NumeroActa == number);
        }

        internal async Task SuspendRecordAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var acta = await db.ActasRegistrales.SingleAsync(x => x.ActaRegistralId == Record);
            acta.Suspendida = true;
            acta.RowVersion = [8, 7, 6, 5, 4, 3, 2, 1];
            await db.SaveChangesAsync();
        }

        internal async Task<string> GetNameAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            return (await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().ActasRegistrales.FindAsync(Record))!.TitularPrincipal;
        }

        internal async Task<List<AuditoriaLog>> AuditAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().AuditoriaLogs.ToListAsync();
        }

        internal async Task<HttpResponseMessage> PostPublicMailAsync(HttpClient browser, string path,
            Dictionary<string, string> fields)
        {
            var operation = $"M06.{path.Split('/')[^1]}";
            var previous = (await AuditAsync()).Count(row => row.Operacion == operation);
            var response = await PostAsync(browser, path, fields);
            await WaitForAuditAsync(rows => rows.Count(row => row.Operacion == operation) > previous);
            return response;
        }

        internal async Task WaitForAuditAsync(Func<List<AuditoriaLog>, bool> predicate)
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (!predicate(await AuditAsync()))
                await Task.Delay(15, deadline.Token);
        }

        internal async Task WaitForDiagnosticAsync(string prefix)
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (!Diagnostics.Any(line => line.StartsWith(prefix, StringComparison.Ordinal)))
                await Task.Delay(15, deadline.Token);
        }

        internal async Task RevokeMaintenanceAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByNameAsync("mantenimiento"))!;
            Assert.True((await users.RemoveClaimAsync(user, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoEscritura))).Succeeded);
        }

        internal async Task UpdateAdministratorAsync(Func<UserManager<ApplicationUser>, ApplicationUser, Task> update)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await update(users, (await users.FindByNameAsync("administrador"))!);
        }

        internal async Task RevokeSatAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var cashier = (await users.FindByNameAsync("caja-sat"))!;
            Assert.True((await users.RemoveClaimAsync(cashier, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CajaSatPago))).Succeeded);
        }

        private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> users,
            string name, string role, string? dni = null, Claim? claim = null, bool confirmed = true)
        {
            var user = new ApplicationUser
            {
                UserName = name, Dni = dni, Email = name + "@example.test",
                EmailConfirmed = dni is not null && confirmed, ReniecCheckedAt = dni is null ? null : DateTimeOffset.UtcNow
            };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
            if (claim is not null)
                Assert.True((await users.AddClaimAsync(user, claim)).Succeeded);
            return user;
        }

        private static Expediente Expediente(Guid id, string number)
        {
            var expediente = new Expediente { ExpedienteId = id, NumeroExpediente = number, CiudadanoId = "80000001", Estado = EstadoExpediente.EnRevision };
            expediente.Pagos.Add(new PagoSat { ExpedienteId = id, Estado = EstadoPagoSat.Confirmada, IdempotencyKey = number, OrdenSatRef = number });
            return expediente;
        }

        internal sealed class TestClock : TimeProvider
        {
            private long ticks = DateTimeOffset.UtcNow.UtcTicks;
            public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref ticks), TimeSpan.Zero);
            internal void Advance(TimeSpan delay) => Interlocked.Add(ref ticks, delay.Ticks);
        }

        private sealed class Mailbox : IIdentityMail
        {
            internal ConcurrentDictionary<(string, IdentityChallengePurpose), string> Messages { get; } = new();
            internal IdentityMailResult NextResult { get; set; } = IdentityMailResult.Accepted;
            internal Func<CancellationToken, Task<IdentityMailResult>>? ControlledSend { get; set; }

            public async Task<IdentityMailResult> SendAsync(string recipient, IdentityChallengePurpose purpose, string content, Guid correlation,
                CancellationToken cancellationToken)
            {
                var result = NextResult;
                NextResult = IdentityMailResult.Accepted;
                if (ControlledSend is { } controlled)
                    result = await controlled(cancellationToken);
                if (result == IdentityMailResult.Accepted)
                    Messages[(recipient, purpose)] = content;
                return result;
            }
        }

        private sealed class Assignments : IAssignedExpedientes
        {
            public List<(string Worker, Guid Record, DateTimeOffset Expires)> Values { get; } = [];

            public Task<IReadOnlyCollection<Guid>> GetActiveAsync(string workerId, CancellationToken cancellationToken) =>
                Task.FromResult<IReadOnlyCollection<Guid>>(Values
                    .Where(value => value.Worker == workerId && value.Expires > DateTimeOffset.UtcNow)
                    .Select(value => value.Record).ToArray());
        }

        private sealed class AuditInterceptor : SaveChangesInterceptor
        {
            public bool FailNext { get; set; }
            public string? FailOperation { get; set; }
            public bool FailCatalog { get; set; }

            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
                InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                if (FailCatalog && data.Context!.ChangeTracker.Entries<ActaRegistral>().Any(entry => entry.State == EntityState.Added))
                {
                    FailCatalog = false;
                    throw new DbUpdateException("fixture de fallo no relacionado con unicidad");
                }

                if (data.Context!.ChangeTracker.Entries<AuditoriaLog>().Any(entry => entry.State == EntityState.Added &&
                    (FailNext || entry.Entity.Operacion == FailOperation)))
                {
                    FailNext = false;
                    FailOperation = null;
                    throw new DbUpdateException("fixture sensible");
                }
                return base.SavingChangesAsync(data, result, cancellationToken);
            }
        }

        private sealed class DiagnosticProvider : ILoggerProvider, ILogger
        {
            public ConcurrentQueue<string> Captured { get; } = new();
            public ILogger CreateLogger(string categoryName) => this;
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
            public void Dispose() { }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                    return;
                var text = formatter(state, exception);
                Captured.Enqueue(text);
            }
        }
    }
}
