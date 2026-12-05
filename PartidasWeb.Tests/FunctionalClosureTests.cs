using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;
using Portal = PartidasWeb.Tests.SecurityWorkflowTests.Portal;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task FunctionalClosureSessionsExpireByProfileAndOnlyRenewOnVoluntaryAction() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
            var staffCookies = new CookieContainer();
            var citizenCookies = new CookieContainer();
            using var staff = await portal.SignInAsync("operador", LoginProfile.PersonalMunicipal, staffCookies);
            using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano, citizenCookies);
            var form = await staff.GetStringAsync("/MesaPartes/Bandeja");
            var token = Portal.Token(form);
            portal.Clock.Advance(TimeSpan.FromMinutes(28));
            Assert.Contains("120", await staff.GetStringAsync("/Cuenta/EstadoSesion"));
            Assert.Contains("1920", await citizen.GetStringAsync("/Cuenta/EstadoSesion"));
            using var avisos = new HttpRequestMessage(HttpMethod.Get, "/RegistroCivil/Alertas");
            avisos.Headers.Add("Sec-Fetch-Mode", "navigate");
            avisos.Headers.Add("Sec-Fetch-User", "?1");
            using var aviso = await citizen.SendAsync(avisos);
            Assert.Equal(HttpStatusCode.Redirect, aviso.StatusCode);
            Assert.Contains("1920", await citizen.GetStringAsync("/Cuenta/EstadoSesion"));
            using var invalid = await Portal.PostAsync(staff, "/Cuenta/ContinuarSesion", []);
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            using var continued = await Portal.PostAsync(staff, "/Cuenta/ContinuarSesion", new() { ["__RequestVerificationToken"] = token });
            Assert.Equal(HttpStatusCode.OK, continued.StatusCode);
            Assert.Contains("1800", await continued.Content.ReadAsStringAsync());
            portal.Clock.Advance(TimeSpan.FromMinutes(29));
            await portal.RestartAsync();
            using var staffRestored = portal.Client(staffCookies);
            using var citizenRestored = portal.Client(citizenCookies);
            using var staffCheck = await staffRestored.GetAsync("/Cuenta/EstadoSesion");
            Assert.Equal(HttpStatusCode.OK, staffCheck.StatusCode);
            portal.Clock.Advance(TimeSpan.FromMinutes(1));
            using var staffExpired = await staffRestored.GetAsync("/Cuenta/EstadoSesion");
            Assert.Equal("/Cuenta/Login", staffExpired.Headers.Location?.AbsolutePath);
            using var citizenActive = await citizenRestored.GetAsync("/Cuenta/EstadoSesion");
            Assert.Equal(HttpStatusCode.OK, citizenActive.StatusCode);
            portal.Clock.Advance(TimeSpan.FromMinutes(2));
            using var citizenExpired = await citizenRestored.GetAsync("/Cuenta/EstadoSesion");
            Assert.Equal("/Cuenta/Login", citizenExpired.Headers.Location?.AbsolutePath);
        });

    [LocalDbFact]
    public Task FunctionalClosureProfileAndEmailPreserveOwnerAndRevokePreviousSessions() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
            var id = await portal.CrearSolicitudVirtualAsync("80000001");
            var original = await ReadAsync(provider, id);
            using var owner = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            using var sibling = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            using var outsider = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
            var profile = await owner.GetStringAsync("/Cuenta/Perfil");
            Assert.Contains("80000001", profile);
            Assert.DoesNotContain("80000002", profile);
            using var request = await RequestEmailAsync(owner, "nuevo@example.test", Portal.Password);
            Assert.Equal(HttpStatusCode.Redirect, request.StatusCode);
            Assert.Contains("80000001@example.test", await owner.GetStringAsync("/Cuenta/Perfil"));
            var link = portal.MailFor("nuevo@example.test", IdentityChallengePurpose.ChangeEmail);
            using var failure = await ConfirmEmailChangeAsync(outsider, link);
            Assert.Equal("/Cuenta/Perfil", failure.Headers.Location?.OriginalString);
            using var confirmed = await ConfirmEmailChangeAsync(owner, link);
            Assert.Equal("/Cuenta/Login", confirmed.Headers.Location?.OriginalString);
            using var revoked = await sibling.GetAsync("/Cuenta/Perfil");
            Assert.Equal("/Cuenta/Login", revoked.Headers.Location?.AbsolutePath);
            using var relogin = await portal.SignInConCorreoAsync("80000001", "nuevo@example.test", Portal.Password);
            Assert.Contains("nuevo@example.test", await relogin.GetStringAsync("/Cuenta/Perfil"));
            using var replay = await ConfirmEmailChangeAsync(relogin, link);
            Assert.Equal("/Cuenta/Perfil", replay.Headers.Location?.OriginalString);
            Assert.True(await portal.NotificarCambioCorreoAsync());
            var notice = portal.MailFor("80000001@example.test", IdentityChallengePurpose.EmailChanged);
            Assert.DoesNotContain("nuevo@example.test", notice);
            Assert.Equal(original.SolicitanteId, (await ReadAsync(provider, id)).SolicitanteId);
            using var invalidPassword = await PostProfileAsync(relogin, "/Cuenta/CambiarContrasena",
                new() { ["Actual"] = "Incorrecta!123", ["Nueva"] = "NuevaFicticia!7890" });
            Assert.Equal("/Cuenta/Perfil", invalidPassword.Headers.Location?.OriginalString);
            using var password = await PostProfileAsync(relogin, "/Cuenta/CambiarContrasena",
                new() { ["Actual"] = Portal.Password, ["Nueva"] = "NuevaFicticia!7890", ["Dni"] = "00000000", ["Nombre"] = "No editable" });
            var confirmacion = password.Headers.Location!.OriginalString;
            Assert.Equal("/Cuenta/Login", new Uri(portal.Address, confirmacion).AbsolutePath);
            Assert.Contains("alert alert-success portal-message", await relogin.GetStringAsync(confirmacion));
            Assert.DoesNotContain("alert alert-success portal-message", await relogin.GetStringAsync(confirmacion));
            using var final = await portal.SignInConCorreoAsync("80000001", "nuevo@example.test", "NuevaFicticia!7890");
            Assert.Contains("80000001", await final.GetStringAsync("/Cuenta/Perfil"));
        });

    [LocalDbFact]
    public Task FunctionalClosureEmailConfirmationNeverLetsTwoAccountsClaimOneDestination() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
            using var first = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            using var firstSibling = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            using var second = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
            const string destination = "compartido@example.test";
            using var req1 = await RequestEmailAsync(first, destination, Portal.Password);
            var link1 = portal.MailFor(destination, IdentityChallengePurpose.ChangeEmail);
            using var req2 = await RequestEmailAsync(second, destination, Portal.Password);
            var link2 = portal.MailFor(destination, IdentityChallengePurpose.ChangeEmail);
            Assert.NotEqual(link1, link2);
            var responses = await Task.WhenAll(ConfirmEmailChangeAsync(first, link1),
                ConfirmEmailChangeAsync(firstSibling, link1), ConfirmEmailChangeAsync(second, link2));
            Assert.Single(responses, reply => reply.Headers.Location?.OriginalString == "/Cuenta/Login");
            foreach (var reply in responses) reply.Dispose();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            Assert.Equal(1, await db.Users.CountAsync(x => x.Email == destination && x.EmailConfirmed));
            Assert.Equal(1, await db.CitizenEmailDispatches.CountAsync(x => x.PreviousAddressProtected != null));
        });

    [LocalDbFact]
    public Task FunctionalClosureEmailLimitsAndUniquenessAreDurableAcrossDestinations() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
            using var owner = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            using var sibling = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            using (var duplicate = await RequestEmailAsync(owner, "80000002@example.test", Portal.Password))
                Assert.False(portal.HasMail("80000002@example.test", IdentityChallengePurpose.ChangeEmail));
            var competing = await Task.WhenAll(RequestEmailAsync(owner, "a@example.test", Portal.Password),
                RequestEmailAsync(sibling, "b@example.test", Portal.Password));
            foreach (var reply in competing) reply.Dispose();
            var issued = Assert.Single(new[] { "a@example.test", "b@example.test" },
                x => portal.HasMail(x, IdentityChallengePurpose.ChangeEmail));
            var oldLink = portal.MailFor(issued, IdentityChallengePurpose.ChangeEmail);
            for (var i = 1; i <= 3; i++)
            {
                portal.Clock.Advance(TimeSpan.FromMinutes(1));
                using var attempt = await RequestEmailAsync(owner, $"envio{i}@example.test", Portal.Password);
                Assert.Equal(i <= 2, portal.HasMail($"envio{i}@example.test", IdentityChallengePurpose.ChangeEmail));
            }
            using var replaced = await ConfirmEmailChangeAsync(owner, oldLink);
            Assert.Equal("/Cuenta/Perfil", replaced.Headers.Location?.OriginalString);
            for (var i = 0; i < 5; i++)
            {
                using var failure = await RequestEmailAsync(i % 2 == 0 ? owner : sibling, $"otro{i}@example.test", "Incorrecta!123");
            }
            portal.Clock.Advance(TimeSpan.FromMinutes(12));
            using (var blocked = await RequestEmailAsync(owner, "bloqueado@example.test", Portal.Password))
                Assert.False(portal.HasMail("bloqueado@example.test", IdentityChallengePurpose.ChangeEmail));
            portal.Clock.Advance(TimeSpan.FromMinutes(3));
            using (var retry = await RequestEmailAsync(owner, "expira@example.test", Portal.Password))
                Assert.True(portal.HasMail("expira@example.test", IdentityChallengePurpose.ChangeEmail));
            portal.Clock.Advance(TimeSpan.FromMinutes(30));
            using var expired = await ConfirmEmailChangeAsync(owner, portal.MailFor("expira@example.test", IdentityChallengePurpose.ChangeEmail));
            Assert.Equal("/Cuenta/Perfil", expired.Headers.Location?.OriginalString);
            Assert.Contains("80000001@example.test", await owner.GetStringAsync("/Cuenta/Perfil"));
        });

    [LocalDbFact]
    public Task FunctionalClosureEmailEnforcesHourlyBudgetAcrossIndependentWindows() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var portal = await OpenClosurePortalAsync(provider, acts[0]);
            using var owner = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            var minute = 0;
            foreach (var next in new[] { 0, 1, 2, 15, 16, 17, 30, 31, 32, 45, 46 })
            {
                portal.Clock.Advance(TimeSpan.FromMinutes(next - minute));
                minute = next;
                var destination = $"hour-{next}@example.test";
                using var response = await RequestEmailAsync(owner, destination, Portal.Password);
                Assert.Equal(next != 46, portal.HasMail(destination, IdentityChallengePurpose.ChangeEmail));
            }
        });

    [ClosureMailpitFact]
    public Task FunctionalClosureMailpitReceivesNewLinkAndNoticeAtOldDestination() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var portal = await OpenClosurePortalAsync(provider, acts[0], mailpit: true);
            using var browser = portal.Client();
            using var inbox = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
                { BaseAddress = MailpitPruebas.Bandeja, Timeout = TimeSpan.FromSeconds(5) };
            const string oldEmail = "80000001@example.test";
            var newEmail = $"cierre-{Guid.NewGuid():N}@example.test";
            using var first = await portal.StartLoginAsync(browser, "80000001", LoginProfile.Ciudadano);
            var otp = await CaptureAsync(oldEmail, "Código de acceso");
            using var login = await Portal.VerifyAsync(browser, await first.Content.ReadAsStringAsync(), otp);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            using var send = await RequestEmailAsync(browser, newEmail, Portal.Password);
            var link = await CaptureAsync(newEmail, "Confirmación de cambio de correo");
            using var confirmed = await ConfirmEmailChangeAsync(browser, link);
            Assert.Equal("/Cuenta/Login", confirmed.Headers.Location?.OriginalString);
            Assert.True(await portal.NotificarCambioCorreoAsync());
            var notice = await CaptureAsync(oldEmail, "Correo de cuenta actualizado");
            Assert.DoesNotContain(newEmail, notice);

            async Task<string> CaptureAsync(string recipient, string subject)
            {
                for (var attempt = 0; attempt < 10; attempt++)
                {
                    using var summaries = await inbox.GetFromJsonAsync<JsonDocument>("/api/v1/messages");
                    foreach (var message in summaries!.RootElement.GetProperty("messages").EnumerateArray())
                    {
                        if (message.GetProperty("Subject").GetString() != $"MiPartida Digital · {subject}" ||
                            !message.GetProperty("To").EnumerateArray().Any(x => x.GetProperty("Address").GetString() == recipient))
                            continue;
                        var id = Uri.EscapeDataString(message.GetProperty("ID").GetString()!);
                        using var content = await inbox.GetFromJsonAsync<JsonDocument>($"/api/v1/message/{id}");
                        var texto = content!.RootElement.GetProperty("Text").GetString()!.Trim();
                        return subject == "Código de acceso" ? texto.Split('\n')[0].Trim() : texto;
                    }
                    await Task.Delay(250);
                }
                throw new InvalidOperationException("Mailpit no recibió el mensaje esperado.");
            }
        });

    [LocalDbFact]
    public Task FunctionalClosureDecisionUsesLiveCapabilityAndOnlyPublishesSafeReasons() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            await AddPersonAsync(provider, "supervisor-sin-concesion", PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos);
            var id = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            var previo = await ReadAsync(provider, id);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var revision = await db.AtencionesPagadas.Where(x => x.ExpedienteId == id).Select(x => x.Revision).SingleAsync();
            var service = scope.ServiceProvider.GetRequiredService<ImposibilidadEmision>();
            Assert.Equal(OriginalResult.Success, await service.ProponerAsync(WorkerRefund, id, revision,
                MotivoDevolucionSat.DocumentoFisicoIrrecuperable, "Evidencia privada ficticia", Guid.NewGuid(), Ct));
            Assert.Empty(await db.DevolucionesSatV2.Where(x => x.ExpedienteId == id).ToListAsync());
            var evaluation = Assert.Single(await service.PendientesAsync(AdminRefund, Ct));
            Assert.Equal(OriginalResult.Missing, await service.ResolverAsync("supervisor-sin-concesion", evaluation.Id, true, "Decisión", Guid.NewGuid(), Ct));
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await identity.UserClaims.Where(x => x.UserId == AdminRefund && x.ClaimValue == PortalPolicies.ResolverImposibilidadEmision)
                .ExecuteDeleteAsync(Ct);
            Assert.Equal(OriginalResult.Missing, await service.ResolverAsync(AdminRefund, evaluation.Id, true, "Decisión", Guid.NewGuid(), Ct));
            identity.UserClaims.Add(new() { UserId = AdminRefund, ClaimType = PortalPolicies.TipoPermiso,
                ClaimValue = PortalPolicies.ResolverImposibilidadEmision });
            await identity.SaveChangesAsync();
            Assert.Equal(OriginalResult.Success, await service.ResolverAsync(AdminRefund, evaluation.Id, true, "Decisión privada", Guid.NewGuid(), Ct));
            Assert.Equal(OriginalResult.Success, await service.ResolverAsync(AdminRefund, evaluation.Id, true, "Decisión privada", Guid.NewGuid(), Ct));
            var caso = Assert.Single(await db.DevolucionesSatV2.Where(x => x.ExpedienteId == id).ToListAsync());
            Assert.Equal(EstadoDevolucionSat.Evaluacion, caso.Estado);
            var result = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.NoEmitible, result.Expediente.Estado);
            Assert.Equal(previo.PlazoHastaUtc, result.PlazoHastaUtc);
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            var avisos = scope.ServiceProvider.GetRequiredService<AvisosOperativos>();
            var aviso = Assert.Single(await avisos.BandejaAsync(OwnerRefund, null, Ct), x => x.Tipo == TipoAvisoTramite.EmisionFisicoIrrecuperable);
            Assert.Null(await avisos.ConsultarAsync("ajeno", aviso.Id, false, Ct));
            Assert.DoesNotContain("privada", AvisosOperativos.Texto(aviso.Tipo));
            var solicitudes = scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
            var historial = await solicitudes.HistorialAsync(OwnerRefund, id, Ct);
            Assert.Single(historial, x => x.Titulo == "Imposibilidad de emisión confirmada");
            Assert.Empty(await solicitudes.HistorialAsync("ajeno", id, Ct));
            Assert.Equal(1, await db.CorreosTramite.CountAsync(x => x.AvisoId == aviso.Id));
        }, administracion: true);

    [LocalDbFact]
    public Task FunctionalClosureResolvesStagedCertificationBeforeDecidingAndBlocksLaterPublication() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            const string signer = "firmante-cierre";
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            var id = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var tarea = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(WorkerRefund, Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x =>
                x.PrepararExistenteAsync(WorkerRefund, id, tarea.Revision, Guid.NewGuid(), Ct)));
            await DispatchCertificationAsync(provider);
            var original = await ReadEmissionAsync(provider, id);
            var comando = Command(original);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_Cierre CHECK ([Estado] <> 'Publicada')");
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, signer, comando));
            var antes = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.ArchivoVerificado, antes.Estado);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_Cierre");
            var revision = await db.AtencionesPagadas.Where(x => x.ExpedienteId == id).Select(x => x.Revision).SingleAsync();
            var service = scope.ServiceProvider.GetRequiredService<ImposibilidadEmision>();
            Assert.Equal(OriginalResult.Success, await service.ProponerAsync(WorkerRefund, id, revision,
                MotivoDevolucionSat.ImposibilidadDefinitivaEmision, "Evidencia privada ficticia", Guid.NewGuid(), Ct));
            var caso = Assert.Single(await service.PendientesAsync(AdminRefund, Ct));
            Assert.Equal(OriginalResult.Success, await service.ResolverAsync(AdminRefund, caso.Id, true, "No existe publicación durable", Guid.NewGuid(), Ct));
            var despues = await ReadEmissionAsync(provider, id);
            Assert.Equal((antes.ArchivoRef, antes.HashFinal), (despues.ArchivoRef, despues.HashFinal));
            Assert.Equal(EstadoEmisionSimulada.Invalidada, despues.Estado);
            Assert.False((await SignAsync(provider, signer, comando)).Exito);
            Assert.False(await UseCertAsync(provider, s => s.VerificarPublicaAsync(despues.CodigoPublico, Ct)));
        }, administracion: true);

    private static async Task<Portal> OpenClosurePortalAsync(ServiceProvider provider, Guid acta, bool mailpit = false)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var portal = new Portal { LocalDbConnection = db.Database.GetConnectionString(), Record = acta, UseMailpit = mailpit };
        await portal.InitializeAsync();
        return portal;
    }

    private static Task<HttpResponseMessage> RequestEmailAsync(HttpClient client, string email, string password) =>
        PostProfileAsync(client, "/Cuenta/SolicitarCambioCorreo", new() { ["Correo"] = email, ["Actual"] = password });

    private static async Task<HttpResponseMessage> PostProfileAsync(HttpClient client, string path, Dictionary<string, string> fields)
    {
        fields["__RequestVerificationToken"] = Portal.Token(await client.GetStringAsync("/Cuenta/Perfil"));
        return await Portal.PostAsync(client, path, fields);
    }

    private static async Task<HttpResponseMessage> ConfirmEmailChangeAsync(HttpClient client, string link)
    {
        const string path = "/Cuenta/ConfirmarCambioCorreo";
        var page = await client.GetStringAsync(path);
        return await Portal.PostAsync(client, path, new() { ["__RequestVerificationToken"] = Portal.Token(page),
            ["Token"] = new Uri(link).Fragment["#token=".Length..] });
    }

    private sealed class ClosureMailpitFactAttribute : FactAttribute
    {
        public ClosureMailpitFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("PARTIDAS_RUN_LOCALDB_REQUEST_TEST") != "1" ||
                Environment.GetEnvironmentVariable("PARTIDAS_RUN_MAILPIT_TEST") != "1")
                Skip = "Requiere LocalDB desechable y Mailpit local.";
        }
    }
}
