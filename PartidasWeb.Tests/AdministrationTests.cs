using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;
using Portal = PartidasWeb.Tests.SecurityWorkflowTests.Portal;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    private const string ClaveMunicipalPrueba = "Fixture!Municipal2026";

    [ClosureMailpitFact]
    public Task AdministrationDisplaysScopedConfirmationsAcrossRedirects() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await CrearAdministradorInicialAsync(provider);
            await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
            using var admin = portal.Client();
            using var inicio = await portal.StartLoginAsync(admin, "admin-inicial", LoginProfile.PersonalMunicipal, password: ClaveMunicipalPrueba);
            Assert.Equal(HttpStatusCode.Redirect, inicio.StatusCode);
            using var worker = await portal.SignInAsync("caja-sin-concesion", LoginProfile.PersonalMunicipal);
            foreach (var ruta in new[] { "/Personal", "/Atencion/Bandeja", "/Certificacion/Bandeja", "/Devoluciones/Bandeja" })
            {
                using var denegada = await worker.GetAsync(ruta);
                Assert.Equal("/Cuenta/AccesoDenegado", denegada.Headers.Location?.AbsolutePath);
            }

            const string usuario = "integral.sin-permiso";
            var correo = $"personal-{Guid.NewGuid():N}@example.test";
            var campos = new Dictionary<string, string>
            {
                ["Usuario"] = usuario, ["Nombre"] = "Personal de prueba", ["Correo"] = correo,
                ["Roles"] = ApplicationRoles.CajeroSat, ["Habilitado"] = "true", ["Motivo"] = "Fixture de confirmación"
            };
            var formulario = await admin.GetStringAsync("/Personal/Editar");
            campos["__RequestVerificationToken"] = Portal.Token(formulario);
            using var alta = await Portal.PostAsync(admin, "/Personal/Guardar", campos);
            Assert.Equal(HttpStatusCode.Redirect, alta.StatusCode);
            var destinoAlta = alta.Headers.Location!.OriginalString;
            var altaHtml = await admin.GetStringAsync(destinoAlta);
            Confirma(altaHtml, "Se creó la cuenta municipal");
            Assert.DoesNotContain("Se creó la cuenta municipal", WebUtility.HtmlDecode(await admin.GetStringAsync(destinoAlta)));

            var id = Portal.Field(altaHtml, "Id");
            campos["Id"] = id;
            campos["Revision"] = Portal.Field(altaHtml, "Revision");
            campos["__RequestVerificationToken"] = Portal.Token(altaHtml);
            campos["Nombre"] = "Personal de prueba actualizado";
            using var editada = await Portal.PostAsync(admin, "/Personal/Guardar", campos);
            Assert.Equal(HttpStatusCode.Redirect, editada.StatusCode);
            var destinoEdicion = editada.Headers.Location!.OriginalString;
            Assert.DoesNotContain("Se guardaron los cambios", await admin.GetStringAsync($"/Personal/Editar/{id}"));
            Confirma(await admin.GetStringAsync(destinoEdicion), "Se guardaron los cambios de la cuenta");
            Assert.DoesNotContain("Se guardaron los cambios", await admin.GetStringAsync(destinoAlta));

            using var enviar = await Portal.PostAsync(admin, "/Personal/EnviarAcceso", new()
            {
                ["id"] = id, ["motivo"] = "Activación", ["__RequestVerificationToken"] = Portal.Token(altaHtml)
            });
            Assert.Equal(HttpStatusCode.Redirect, enviar.StatusCode);
            var destinoEnvio = enviar.Headers.Location!.OriginalString;
            Confirma(await admin.GetStringAsync(destinoEnvio), "El servicio de correo aceptó el enlace");
            Assert.DoesNotContain("aceptó el enlace", WebUtility.HtmlDecode(await admin.GetStringAsync(destinoEnvio)));

            using var bandeja = new HttpClient { BaseAddress = MailpitPruebas.Bandeja };
            using var mensajes = await bandeja.GetFromJsonAsync<JsonDocument>("/api/v1/messages");
            var entrada = Assert.Single(mensajes!.RootElement.GetProperty("messages").EnumerateArray(), x =>
                x.GetProperty("To").EnumerateArray().Any(d => d.GetProperty("Address").GetString() == correo));
            using var mensaje = await bandeja.GetFromJsonAsync<JsonDocument>(
                $"/api/v1/message/{Uri.EscapeDataString(entrada.GetProperty("ID").GetString()!)}");
            var texto = mensaje!.RootElement.GetProperty("Text").GetString()!;
            var token = Regex.Match(texto, "#token=([a-zA-Z0-9_-]+)").Groups[1].Value;
            Assert.NotEmpty(token);
            using var activacion = portal.Client();
            var acceso = await activacion.GetStringAsync("/Personal/ConfirmarAcceso");
            using var activada = await Portal.PostAsync(activacion, "/Personal/ConfirmarAcceso", new()
            {
                ["Token"] = token, ["Password"] = ClaveMunicipalPrueba, ["ConfirmPassword"] = ClaveMunicipalPrueba,
                ["__RequestVerificationToken"] = Portal.Token(acceso)
            });
            Assert.Equal(HttpStatusCode.Redirect, activada.StatusCode);
            var destinoAcceso = activada.Headers.Location!.OriginalString;
            Assert.DoesNotContain("contraseña quedó establecida", WebUtility.HtmlDecode(await activacion.GetStringAsync("/Cuenta/Login")));
            Confirma(await activacion.GetStringAsync(destinoAcceso), "Tu contraseña quedó establecida");
            Assert.DoesNotContain("contraseña quedó establecida", WebUtility.HtmlDecode(await activacion.GetStringAsync(destinoAcceso)));
            using var inicioSinPermiso = await portal.StartLoginAsync(activacion, usuario, LoginProfile.PersonalMunicipal, password: ClaveMunicipalPrueba);
            Assert.Equal(HttpStatusCode.Redirect, inicioSinPermiso.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await activacion.GetAsync("/")).StatusCode);
            foreach (var ruta in new[] { "/Personal", "/PagosSat/Caja", "/Certificacion/Bandeja", "/Devoluciones/Bandeja" })
            {
                using var denegada = await activacion.GetAsync(ruta);
                Assert.Equal("/Cuenta/AccesoDenegado", denegada.Headers.Location?.AbsolutePath);
            }

            static void Confirma(string html, string mensaje)
            {
                Assert.Contains("alert alert-success portal-message", html);
                Assert.Contains(mensaje, WebUtility.HtmlDecode(html));
            }
        }, administracion: true);

    [LocalDbFact]
    public Task AdministrationReassignmentShowsInstitutionalNamesAndPreservesEligibleIds() => WithDatabaseAsync(async (provider, _, acts) =>
    {
        var adminId = await CrearAdministradorInicialAsync(provider);
        var actual = await CrearTrabajador("trabajador-actual", "Trabajador actual");
        Assert.True(await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync(actual, true, Ct)));
        var expediente = (await PayForAttentionAsync(provider, "reasignacion-owner", acts[0])).ExpedienteId;
        var relevo = await CrearTrabajador("relevo-institucional", "Celia Ficticia");
        var sinNombre = await CrearTrabajador("relevo-sin-nombre", "Nombre temporal");
        var noDisponible = await CrearTrabajador("no-disponible", "Fuera de turno");
        Assert.True(await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync(relevo, true, Ct)));
        Assert.True(await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync(sinNombre, true, Ct)));
        await using var scope = provider.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        (await identity.Users.SingleAsync(u => u.Id == sinNombre, Ct)).NombreCompleto = null;
        await identity.SaveChangesAsync(Ct);
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var tarea = await db.AtencionesPagadas.AsNoTracking().SingleAsync(x => x.ExpedienteId == expediente, Ct);
        Assert.Equal(actual, tarea.TrabajadorId);

        await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
        using var admin = portal.Client();
        using var login = await portal.StartLoginAsync(admin, "admin-inicial", LoginProfile.PersonalMunicipal, password: ClaveMunicipalPrueba);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        const string supervision = "/Atencion/Supervision";
        var html = await admin.GetStringAsync(supervision);
        Assert.Contains($"<option value=\"{relevo}\">Celia Ficticia (relevo-institucional)</option>", html);
        Assert.Contains($"<option value=\"{sinNombre}\">relevo-sin-nombre</option>", html);
        Assert.DoesNotContain($"<option value=\"{actual}\">", html);
        Assert.DoesNotContain($"<option value=\"{noDisponible}\">", html);
        Assert.Contains($"for=\"trabajador-{expediente}\">Trabajador disponible</label>", html);
        Assert.Contains($"id=\"trabajador-{expediente}\"", html);
        using var sinPermiso = await portal.SignInAsync("caja-sin-concesion", LoginProfile.PersonalMunicipal);
        using var denegada = await sinPermiso.GetAsync(supervision);
        Assert.Equal("/Cuenta/AccesoDenegado", denegada.Headers.Location?.AbsolutePath);

        var reasignar = $"/Atencion/Reasignar/{expediente}";
        var campos = new Dictionary<string, string>
        {
            ["revision"] = tarea.Revision.ToString(), ["trabajador"] = relevo, ["motivo"] = "Relevo ficticio"
        };
        using var sinToken = await Portal.PostAsync(admin, reasignar, campos);
        Assert.Equal(HttpStatusCode.BadRequest, sinToken.StatusCode);
        campos["__RequestVerificationToken"] = Portal.Token(html);
        using var guardado = await Portal.PostAsync(admin, reasignar, campos);
        Assert.Equal(HttpStatusCode.Redirect, guardado.StatusCode);
        Assert.Equal(relevo, (await db.AtencionesPagadas.AsNoTracking().SingleAsync(x => x.ExpedienteId == expediente, Ct)).TrabajadorId);

        Task<string> CrearTrabajador(string usuario, string nombre)
        {
            var cambio = Cambio(usuario, ApplicationRoles.OperadorMesaPartes, PortalPolicies.AtenderExpediente);
            cambio.Nombre = nombre;
            return CrearYActivarAsync(provider, adminId, cambio);
        }
    }, administracion: true);

    [LocalDbFact]
    public Task AdministrationEnforcesScopedDelegationActivationAndImmediateRevocation() => WithDatabaseAsync(async (provider, _, acts) =>
    {
        var admin = await CrearAdministradorInicialAsync(provider);
        var workerEdit = Cambio("trabajador-ficticio", ApplicationRoles.OperadorMesaPartes, PortalPolicies.AtenderExpediente);
        var alta = await PersonalAsync(provider, s => s.CambiarAsync(admin, workerEdit, Guid.NewGuid(), Ct));
        Assert.True(alta.Exito, alta.Codigo);
        var worker = alta.Id!;
        Assert.False(await TienePermisoAsync(provider, worker, PortalPolicies.AtenderExpediente));
        var access = await PersonalAsync(provider, s => s.SolicitarAccesoAsync(admin, worker, "Entrega inicial", Guid.NewGuid(), Ct));
        Assert.NotNull(access.Acceso);
        Assert.True(await PersonalAsync(provider, s => s.CompletarAccesoAsync(worker, access.Acceso!.Token, ClaveMunicipalPrueba, Guid.NewGuid(), Ct)));
        Assert.False(await PersonalAsync(provider, s => s.CompletarAccesoAsync(worker, access.Acceso!.Token, ClaveMunicipalPrueba, Guid.NewGuid(), Ct)));
        Assert.True(await TienePermisoAsync(provider, worker, PortalPolicies.AtenderExpediente));
        Assert.True(await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync(worker, true, Ct)));
        var assigned = (await PayForAttentionAsync(provider, "gestion-cuenta-owner", acts[0])).ExpedienteId;
        Assert.Single(await UseAttentionAsync(provider, s => s.BandejaAsync(worker, Ct)));

        var restricted = Cambio("admin-acotado", ApplicationRoles.Administrador, PortalPolicies.GestionarPersonal, PortalPolicies.DelegarPermisos);
        restricted.Delegables = [PortalPolicies.AtenderExpediente];
        var delegated = await CrearYActivarAsync(provider, admin, restricted);
        var overreach = Cambio("caja-no-delegada", ApplicationRoles.CajeroSat, PortalPolicies.EjecutarDevolucionSat);
        Assert.Equal("ALCANCE_INVALIDO", (await PersonalAsync(provider, s => s.CambiarAsync(delegated, overreach, Guid.NewGuid(), Ct))).Codigo);
        Assert.True((await PersonalAsync(provider, s => s.CambiarAsync(delegated,
            Cambio("otro-trabajador", ApplicationRoles.OperadorMesaPartes, PortalPolicies.AtenderExpediente), Guid.NewGuid(), Ct))).Exito);
        var ego = Cambio("admin-acotado", ApplicationRoles.Administrador, PortalPolicies.GestionarPersonal, PortalPolicies.ConsultarAuditoria);
        ego.Id = delegated;
        Assert.Equal("CAMBIO_NO_PERMITIDO", (await PersonalAsync(provider, s => s.CambiarAsync(delegated, ego, Guid.NewGuid(), Ct))).Codigo);
        Assert.False(await TienePermisoAsync(provider, delegated, PortalPolicies.EjecutarDevolucionSat));

        var edit = Assert.IsType<CambioPersonal>(await PersonalAsync(provider, s => s.ConsultarAsync(admin, worker, Ct)));
        edit.Habilitado = false;
        edit.Motivo = "Cambio de turno";
        Assert.True((await PersonalAsync(provider, s => s.CambiarAsync(admin, edit, Guid.NewGuid(), Ct))).Exito);
        Assert.False(await TienePermisoAsync(provider, worker, PortalPolicies.AtenderExpediente));
        Assert.Empty(await UseAttentionAsync(provider, s => s.BandejaAsync(worker, Ct)));
        var queued = (await PayForAttentionAsync(provider, "gestion-cuenta-owner", acts[1])).ExpedienteId;
        Assert.Equal(EstadoExpediente.ColaTrabajador, (await ReadAsync(provider, queued)).Expediente.Estado);
        var relevo = await CrearYActivarAsync(provider, admin, Cambio("relevo-ficticio", ApplicationRoles.OperadorMesaPartes,
            PortalPolicies.AtenderExpediente));
        Assert.True(await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync(relevo, true, Ct)));
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var tarea = await db.AtencionesPagadas.AsNoTracking().SingleAsync(x => x.ExpedienteId == assigned);
        Assert.Equal(worker, tarea.TrabajadorId);
        Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, s => s.ReasignarAsync(admin, assigned, tarea.Revision,
            relevo, "Reasignación por deshabilitación", Guid.NewGuid(), Ct)));
        Assert.Equal(relevo, (await db.AtencionesPagadas.AsNoTracking().SingleAsync(x => x.ExpedienteId == assigned)).TrabajadorId);
        Assert.Contains(await db.AuditoriaLogs.ToListAsync(), x => x.Operacion == "PERSONAL_DESHABILITADO" && x.DetalleHash != null);
        edit = Assert.IsType<CambioPersonal>(await PersonalAsync(provider, s => s.ConsultarAsync(admin, worker, Ct)));
        edit.Habilitado = true;
        edit.Permisos = [];
        edit.Motivo = "Reactivación con nueva función";
        Assert.True((await PersonalAsync(provider, s => s.CambiarAsync(admin, edit, Guid.NewGuid(), Ct))).Exito);
        Assert.False(await TienePermisoAsync(provider, worker, PortalPolicies.AtenderExpediente));
        Assert.Contains(await db.AuditoriaLogs.ToListAsync(), x => x.Operacion == "PERSONAL_REACTIVADO");
    }, administracion: true);

    [LocalDbFact]
    public Task AdministrationPreservesLastEnabledAdministratorUnderConcurrentChanges() => WithDatabaseAsync(async (provider, _, _) =>
    {
        var initial = await CrearAdministradorInicialAsync(provider);
        var template = Cambio("admin-relevo", ApplicationRoles.Administrador, PortalPolicies.GestionarPersonal, PortalPolicies.DelegarPermisos,
            PortalPolicies.ConsultarAuditoria, PortalPolicies.ConsultarPanelAdministrativo, PortalPolicies.ConsultarFinanzas,
            PortalPolicies.ConsultarIncidencias, PortalPolicies.ReasignarExpediente, PortalPolicies.SupervisarPlazos, PortalPolicies.AutorizarDevolucionSat);
        template.Delegables = PersonalMunicipal.PermisosMunicipales.ToArray();
        var second = await CrearYActivarAsync(provider, initial, template);
        var delegacion = await PersonalAsync(provider, s => s.ConsultarAsync(initial, second, Ct));
        Assert.NotNull(delegacion);
        var firstEdit = Assert.IsType<CambioPersonal>(await PersonalAsync(provider, s => s.ConsultarAsync(second, initial, Ct)));
        delegacion!.Habilitado = false;
        delegacion.Motivo = "Relevo ficticio uno";
        firstEdit.Habilitado = false;
        firstEdit.Motivo = "Relevo ficticio dos";
        var resultados = await Task.WhenAll(PersonalAsync(provider, s => s.CambiarAsync(initial, delegacion, Guid.NewGuid(), Ct)),
            PersonalAsync(provider, s => s.CambiarAsync(second, firstEdit, Guid.NewGuid(), Ct)));
        Assert.Single(resultados, x => x.Exito);
        Assert.Single(await Task.WhenAll(TienePermisoAsync(provider, initial, PortalPolicies.GestionarPersonal),
            TienePermisoAsync(provider, second, PortalPolicies.GestionarPersonal)), habilitado => habilitado);
        Assert.False(await PersonalAsync(provider, s => s.AprovisionarAsync("duplicado-ficticio", "duplicado@example.test", ClaveMunicipalPrueba, Ct)));
        var survivor = resultados[0].Exito ? "admin-inicial" : "admin-relevo";
        Assert.True(await PersonalAsync(provider, s => s.RecuperarAdministradorAsync(survivor, $"{survivor}@example.test", ClaveMunicipalPrueba, Ct)));
    }, administracion: true);

    [LocalDbFact]
    public Task AdministrationCalculatesPeriodMetricsAndReadsFinancialAndCommunicationFacts() => WithDatabaseAsync(async (provider, clock, acts) =>
    {
        await AddRefundPeopleAsync(provider);
        const string signer = "firmante-panel-ficticio";
        await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
        var refunded = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
        Assert.True((await ProposeRefundAsync(provider, WorkerRefund, refunded)).Exito);
        var refund = await RefundCaseAsync(provider, refunded);
        Assert.True((await ManageRefundAsync(provider, refund, "Autorizar")).Exito);
        Assert.True((await ExecuteRefundAsync(provider, await OwnerRefundOrderAsync(provider, refund.Id), Guid.NewGuid())).Exito);
        await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarApto);
        var published = (await PayForAttentionAsync(provider, OwnerRefund, acts[1])).ExpedienteId;
        var active = (await PayForAttentionAsync(provider, OwnerRefund, acts[2])).ExpedienteId;
        clock.Advance(TimeSpan.FromHours(12));
        var emision = await ReadEmissionAsync(provider, published);
        Assert.True((await SignAsync(provider, signer, Command(emision))).Exito);
        clock.Advance(TimeSpan.FromHours(37));
        Assert.True(await DispatchOneAsync(provider)); // Fixture accounts lack a confirmed address.
        await using var scope = provider.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        (await identity.Users.SingleAsync(u => u.Id == WorkerRefund, Ct)).NombreCompleto = "Celia Ficticia";
        await identity.SaveChangesAsync(Ct);
        var admin = scope.ServiceProvider.GetRequiredService<ConsultasAdministrativas>();
        var peru = FiltroAdmin.Crear(null, null, null, new DateTimeOffset(2026, 2, 1, 3, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 1, 1), peru.Desde);
        Assert.Equal(new DateTimeOffset(2026, 2, 1, 5, 0, 0, TimeSpan.Zero), peru.HastaExclusivoUtc);
        var filter = FiltroAdmin.Crear(null, null, null, clock.GetUtcNow());
        var indicators = await admin.IndicadoresAsync(filter, Ct);
        Assert.Equal((3, 1, 1, 1, 1), (indicators.Solicitudes, indicators.Entregas, indicators.Activos, indicators.Vencidos, indicators.ATiempo));
        Assert.Equal(12, indicators.HorasPromedio!.Value, 8);
        Assert.Equal((40.20m, 13.40m, 26.80m), (indicators.Bruta, indicators.Devuelta, indicators.Neta));
        Assert.Equal(3, (await admin.PagosAsync(filter, 1, Ct)).Count);
        Assert.Equal(refunded, Assert.Single(await admin.DevolucionesAsync(filter, 1, Ct)).Expediente);
        Assert.NotEmpty(await admin.IncidenciasAsync(filter, 1, Ct));
        var supervision = await admin.SupervisionAsync(filter, 1, Ct);
        var responsable = Assert.Single(supervision.Carga);
        Assert.Equal(WorkerRefund, responsable.Responsable);
        Assert.Equal("Celia Ficticia (operador-devolucion)", responsable.Etiqueta);
        var expedienteActivo = Assert.Single(supervision.Expedientes);
        Assert.Equal(active, expedienteActivo.Expediente);
        Assert.Equal(responsable.Etiqueta, expedienteActivo.Actor);
        await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
        var permisoPanel = new System.Security.Claims.Claim(PortalPolicies.TipoPermiso, PortalPolicies.ConsultarPanelAdministrativo);
        await portal.UpdateAdministratorAsync(async (users, user) =>
        {
            Assert.True((await users.AddClaimAsync(user, permisoPanel)).Succeeded);
            Assert.True((await users.AddClaimAsync(user, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.SupervisarPlazos))).Succeeded);
        });
        using var navegador = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        var supervisionHtml = WebUtility.HtmlDecode(await navegador.GetStringAsync("/Administracion/Supervision"));
        Assert.Contains(">Responsable</th>", supervisionHtml);
        Assert.Equal(2, Regex.Matches(supervisionHtml, Regex.Escape(responsable.Etiqueta!)).Count);
        using var sinSupervision = await portal.SignInAsync("caja-sin-concesion", LoginProfile.PersonalMunicipal);
        using var supervisionDenegada = await sinSupervision.GetAsync("/Administracion/Supervision");
        Assert.Equal("/Cuenta/AccesoDenegado", supervisionDenegada.Headers.Location?.AbsolutePath);
        var panel = System.Net.WebUtility.HtmlDecode(await navegador.GetStringAsync(
            $"/Administracion?desde={filter.Desde:yyyy-MM-dd}&hasta={filter.Hasta:yyyy-MM-dd}"));
        Assert.Contains("Estado actual", panel);
        Assert.Contains("1 de 1 entregas dentro del plazo", panel);
        Assert.Contains("S/ 26.80", panel);
        Assert.Contains("portal-anillo", panel);
        var solicitud = scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
        var historial = (await solicitud.HistorialAsync(OwnerRefund, refunded, Ct)).Select(x => x.Titulo).ToList();
        Assert.Contains("Devolución autorizada", historial);
        Assert.True(historial.IndexOf("Devolución autorizada") < historial.IndexOf("Devolución completada"));
        var sinMovimientos = System.Net.WebUtility.HtmlDecode(await navegador.GetStringAsync(
            "/Administracion?desde=2000-01-01&hasta=2000-01-07"));
        Assert.Contains("Sin entregas para calcular el cumplimiento", sinMovimientos);
        Assert.DoesNotContain("NaN", sinMovimientos);
        Assert.DoesNotContain("portal-anillo", sinMovimientos);
        Assert.DoesNotContain("Exportar", sinMovimientos);
    }, administracion: true);

    [LocalDbFact]
    public Task AdministrationFiltersAndProtectsAuditFromUpdatesAndDeletions() => WithDatabaseAsync(async (provider, clock, _) =>
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var query = scope.ServiceProvider.GetRequiredService<ConsultasAdministrativas>();
        const string actor = "abcDEF012345_-67GhIJ";
        const string valorPrivado = "secreto-ficticio@example.test";
        var batch = Enumerable.Range(0, 27).Select(i => new AuditoriaLog { ActorId = actor, Recurso = "M08", Operacion = "Administracion.Auditoria",
            CodigoError = valorPrivado, FechaUtc = clock.GetUtcNow().AddSeconds(i), CorrelationId = Guid.NewGuid(), Resultado = ResultadoAuditoria.Exito }).ToArray();
        db.AuditoriaLogs.AddRange(batch);
        await db.SaveChangesAsync();
        var filter = FiltroAdmin.Crear(null, null, null, clock.GetUtcNow());
        var page = await query.AuditoriaAsync(filter, 1, actor, "Administracion.Auditoria", "M08", ResultadoAuditoria.Exito, Ct);
        var next = await query.AuditoriaAsync(filter, 2, actor, "Administracion.Auditoria", "M08", ResultadoAuditoria.Exito, Ct);
        Assert.Equal(26, page.Count);
        Assert.All(page, fila =>
        {
            Assert.Equal("Identidad reservada o cuenta no disponible", fila.Actor);
            Assert.Equal(actor, fila.ReferenciaActor);
        });
        Assert.Equal(2, next.Count);
        Assert.DoesNotContain(valorPrivado, System.Text.Json.JsonSerializer.Serialize(page));
        var update = await Assert.ThrowsAsync<SqlException>(() => db.AuditoriaLogs.Where(x => x.AuditoriaLogId == batch[0].AuditoriaLogId)
            .ExecuteUpdateAsync(x => x.SetProperty(a => a.Operacion, "alterada"), Ct));
        Assert.Equal(51074, update.Number);
        var delete = await Assert.ThrowsAsync<SqlException>(() => db.AuditoriaLogs.Where(x => x.AuditoriaLogId == batch[0].AuditoriaLogId).ExecuteDeleteAsync(Ct));
        Assert.Equal(51074, delete.Number);
        db.AuditoriaLogs.Add(new() { ActorId = "dni-no-publicable", Recurso = "dni-privado-76481395", Operacion = "OTP-999999",
            FechaUtc = clock.GetUtcNow().AddMinutes(1), CorrelationId = Guid.NewGuid(), Resultado = ResultadoAuditoria.Exito });
        await db.SaveChangesAsync();
        var redacted = await query.AuditoriaAsync(filter, 1, null, null, null, null, Ct);
        var serializado = System.Text.Json.JsonSerializer.Serialize(redacted);
        Assert.DoesNotContain("OTP-999999", serializado);
        Assert.DoesNotContain("dni-privado-76481395", serializado);
        Assert.DoesNotContain("dni-no-publicable", serializado);

        var administrator = await CrearAdministradorInicialAsync(provider);
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.AuditoriaLogs ADD CONSTRAINT CK_Test_RequiredAdminAudit CHECK (Operacion <> 'PERSONAL_ALTA')");
        await Assert.ThrowsAsync<DbUpdateException>(() => PersonalAsync(provider, s => s.CambiarAsync(administrator,
            Cambio("alta-sin-auditoria", ApplicationRoles.OperadorMesaPartes), Guid.NewGuid(), Ct)));
        var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        Assert.False(await identity.Users.AnyAsync(x => x.UserName == "alta-sin-auditoria"));
    }, administracion: true);

    [LocalDbFact]
    public Task AdministrationAuditResolvesOnlyMunicipalIdentitiesAndFiltersBeforePaging() => WithDatabaseAsync(async (provider, clock, acts) =>
    {
        const string municipal = "2f2caf97-2187-4191-9dd8-5a20391052b0";
        const string ciudadano = "c485db0a-95b9-4b79-ba8b-458122c93855";
        const string usuario = "auditor-ficticio";
        const string nombre = "Nombre completo de prueba";
        const string nombreCiudadano = "Identidad ciudadana ficticia reservada";
        await AddPersonAsync(provider, municipal, PortalPolicies.Trabajador, null);
        await AddPersonAsync(provider, ciudadano, PortalPolicies.Ciudadano, null);
        await AddPersonAsync(provider, "caja-ficticia", PortalPolicies.CajeroSat, null);
        await using var scope = provider.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var cuenta = await identity.Users.SingleAsync(u => u.Id == municipal, Ct);
        cuenta.NombreCompleto = nombre;
        cuenta.UserName = usuario;
        var persona = await identity.Users.SingleAsync(u => u.Id == ciudadano, Ct);
        persona.NombreCompleto = nombreCiudadano;
        persona.Dni = "80000123";
        await identity.SaveChangesAsync(Ct);
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        // Referencias que ya existirían en la bitácora para las tres cuentas de la fixture.
        var hechos = Enumerable.Range(0, 27).Select(i => Evento("jDVNZ8Nztsy-53LK9et-", i)).ToArray();
        db.AuditoriaLogs.AddRange(hechos);
        var delCiudadano = Evento("MWGGsyZ1hdzI1ner-nAs", 30);
        var deCaja = Evento("HGyZPqnDo5dSDmzKYVXU", 31);
        var delSistema = Evento("M08", 32);
        var anonimo = Evento(null, 33);
        db.AuditoriaLogs.AddRange(delCiudadano, deCaja, delSistema, anonimo);
        await db.SaveChangesAsync(Ct);

        var query = scope.ServiceProvider.GetRequiredService<ConsultasAdministrativas>();
        var filtro = FiltroAdmin.Crear(null, null, null, clock.GetUtcNow());
        foreach (var criterio in new[] { nombre.ToUpperInvariant(), usuario, municipal, hechos[0].ActorId })
        {
            var primera = await Consultar(criterio, 1);
            Assert.Equal(26, primera.Count);
            Assert.All(primera, fila => Assert.Equal($"{nombre} ({usuario})", fila.Actor));
            Assert.Equal(2, (await Consultar(criterio, 2)).Count);
            Assert.Equal(hechos[^1].CorrelationId, primera[0].Correlacion);
            Assert.Equal(hechos[0].ActorId, primera[0].ReferenciaActor);
        }
        Assert.Empty(await Consultar(nombreCiudadano, 1));
        Assert.Empty(await Consultar("80000123", 1));
        Assert.Empty(await Consultar(ciudadano, 1));
        var filas = (await Consultar(null, 1)).ToDictionary(x => x.Correlacion!.Value);
        Assert.Equal("Identidad reservada o cuenta no disponible", filas[delCiudadano.CorrelationId].Actor);
        Assert.Equal("Anónimo", filas[anonimo.CorrelationId].Actor);
        Assert.Equal("Sistema", filas[delSistema.CorrelationId].Actor);
        Assert.Equal("M08", filas[delSistema.CorrelationId].ReferenciaActor);
        Assert.Equal("caja-ficticia", filas[deCaja.CorrelationId].Actor);

        await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
        await portal.UpdateAdministratorAsync(async (users, user) =>
            Assert.True((await users.AddClaimAsync(user, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.ConsultarAuditoria))).Succeeded));
        using var navegador = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        var ruta = $"/Administracion/Auditoria?desde={filtro.Desde:yyyy-MM-dd}&hasta={filtro.Hasta:yyyy-MM-dd}";
        var html = WebUtility.HtmlDecode(await navegador.GetStringAsync(ruta + $"&actor={Uri.EscapeDataString(nombre)}"));
        Assert.Contains("for=\"filtro-actor\">Actor</label>", html);
        Assert.Contains($"{nombre} ({usuario})", html);
        Assert.Contains($"Referencia técnica: {hechos[0].ActorId}", html);
        Assert.Contains("Siguiente", html);
        Assert.DoesNotContain(nombreCiudadano, html);
        using var sinPermiso = await portal.SignInAsync("caja-sin-concesion", LoginProfile.PersonalMunicipal);
        using var denegada = await sinPermiso.GetAsync(ruta);
        Assert.Equal("/Cuenta/AccesoDenegado", denegada.Headers.Location?.AbsolutePath);

        Task<List<FilaAdmin>> Consultar(string? actor, int pagina) =>
            query.AuditoriaAsync(filtro, pagina, actor, "Administracion.Auditoria", "M08", ResultadoAuditoria.Exito, Ct);
        AuditoriaLog Evento(string? actor, int segundo) => new()
        {
            ActorId = actor, Recurso = "M08", Operacion = "Administracion.Auditoria", FechaUtc = clock.GetUtcNow().AddSeconds(segundo),
            CorrelationId = Guid.NewGuid(), Resultado = ResultadoAuditoria.Exito
        };
    }, administracion: true);

    private static CambioPersonal Cambio(string nombre, string rol, params string[] permisos) => new()
    {
        Usuario = nombre, Nombre = nombre, Correo = $"{nombre}@example.test", Roles = [rol], Permisos = permisos, Motivo = "Operación de fixture"
    };

    private static async Task<string> CrearAdministradorInicialAsync(ServiceProvider provider)
    {
        Assert.True(await PersonalAsync(provider, s => s.AprovisionarAsync("admin-inicial", "admin-inicial@example.test", ClaveMunicipalPrueba, Ct)));
        await using var scope = provider.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByNameAsync("admin-inicial"))!.Id;
    }

    private static async Task<string> CrearYActivarAsync(ServiceProvider provider, string admin, CambioPersonal modelo)
    {
        var result = await PersonalAsync(provider, s => s.CambiarAsync(admin, modelo, Guid.NewGuid(), Ct));
        Assert.True(result.Exito, result.Codigo);
        var id = result.Id!;
        var acceso = await PersonalAsync(provider, s => s.SolicitarAccesoAsync(admin, id, "Activación ficticia", Guid.NewGuid(), Ct));
        Assert.NotNull(acceso.Acceso);
        Assert.True(await PersonalAsync(provider, s => s.CompletarAccesoAsync(id, acceso.Acceso!.Token, ClaveMunicipalPrueba, Guid.NewGuid(), Ct)));
        return id;
    }

    private static async Task<T> PersonalAsync<T>(ServiceProvider provider, Func<PersonalMunicipal, Task<T>> op)
    {
        await using var scope = provider.CreateAsyncScope();
        return await op(scope.ServiceProvider.GetRequiredService<PersonalMunicipal>());
    }

    private static async Task<bool> TienePermisoAsync(ServiceProvider provider, string id, string permiso)
    {
        await using var scope = provider.CreateAsyncScope();
        var http = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var actor = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(CitizenIdentity.ProfileClaim, CitizenIdentity.InstitutionalProfile)], "Fixture"));
        http.HttpContext = new DefaultHttpContext { User = actor, RequestServices = scope.ServiceProvider };
        try { return (await scope.ServiceProvider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(actor, permiso)).Succeeded; }
        finally { http.HttpContext = null; }
    }
}
