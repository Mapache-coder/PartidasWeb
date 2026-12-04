using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Controllers;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [Fact]
    public void CommunicationsMvcRequiresAuthenticationAndAntiforgeryForWriting()
    {
        var controller = typeof(NotificacionesController);
        Assert.True(Attribute.IsDefined(controller, typeof(AuthorizeAttribute)));
        Assert.True(Assert.IsType<ResponseCacheAttribute>(Attribute.GetCustomAttribute(controller, typeof(ResponseCacheAttribute))).NoStore);
        var action = controller.GetMethod(nameof(NotificacionesController.Leer))!;
        Assert.True(Attribute.IsDefined(action, typeof(HttpPostAttribute)));
        Assert.True(Attribute.IsDefined(action, typeof(ValidateAntiForgeryTokenAttribute)));
    }

    [LocalDbFact]
    public Task CommunicationsPersistBusinessEventsAndReadOnlyOwnNotices() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            const string signer = "comunicaciones-firmante";
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            var refund = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            Assert.True((await ProposeRefundAsync(provider, WorkerRefund, refund)).Exito);
            var caso = await RefundCaseAsync(provider, refund);
            Assert.True((await ManageRefundAsync(provider, caso, "Denegar")).Exito);
            caso = await RefundCaseAsync(provider, refund);
            Assert.True((await ManageRefundAsync(provider, caso, "Reevaluar", "Nueva evidencia ficticia")).Exito);
            caso = await RefundCaseAsync(provider, refund);
            var authorization = Guid.NewGuid();
            Assert.True((await ManageRefundAsync(provider, caso, "Autorizar", key: authorization)).Exito);
            Assert.True((await ManageRefundAsync(provider, caso, "Autorizar", key: authorization)).Exito);
            var orden = await OwnerRefundOrderAsync(provider, caso.Id);
            var execution = Guid.NewGuid();
            Assert.True((await ExecuteRefundAsync(provider, orden, execution)).Exito);
            Assert.True((await ExecuteRefundAsync(provider, orden, execution)).Exito);

            await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarApto);
            var delivery = (await PayForAttentionAsync(provider, OwnerRefund, acts[1])).ExpedienteId;
            var emision = await ReadEmissionAsync(provider, delivery);
            Assert.True((await SignAsync(provider, signer, Command(emision))).Exito);
            Assert.True((await SignAsync(provider, signer, Command(emision))).Exito);

            await using (var seguimiento = provider.CreateAsyncScope())
            {
                var solicitudes = seguimiento.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
                var propios = await solicitudes.ConsultarAsync(OwnerRefund, null, Ct);
                var devuelta = Assert.Single(propios, x => x.ExpedienteId == refund);
                var entregada = Assert.Single(propios, x => x.ExpedienteId == delivery);
                Assert.True(devuelta.TieneDevolucion);
                Assert.False(entregada.TieneDevolucion);
                Assert.All(propios, x =>
                {
                    Assert.NotNull(x.PlazoHastaUtc);
                    Assert.False(x.MostrarPlazoEmision);
                });
            }

            var all = await UseAvisosAsync(provider, s => s.BandejaAsync(OwnerRefund, null, Ct));
            (Guid, TipoAvisoTramite)[] expected =
            [
                (refund, TipoAvisoTramite.SolicitudRegistrada), (refund, TipoAvisoTramite.PagoConfirmado),
                (refund, TipoAvisoTramite.EmisionImposible), (refund, TipoAvisoTramite.DevolucionAutorizada),
                (refund, TipoAvisoTramite.DevolucionDenegada), (refund, TipoAvisoTramite.DevolucionCompletada),
                (delivery, TipoAvisoTramite.SolicitudRegistrada), (delivery, TipoAvisoTramite.PagoConfirmado),
                (delivery, TipoAvisoTramite.DocumentoDisponible)
            ];
            Assert.Equal(expected.Order(), all.Select(a => (a.ExpedienteId, a.Tipo)).Order());
            Assert.All(all, a =>
            {
                Assert.Equal(OwnerRefund, a.DestinatarioId);
                Assert.Equal(AmbitoAvisoTramite.Ciudadano, a.Ambito);
            });
            Assert.Empty(await UseAvisosAsync(provider, s => s.BandejaAsync("Ajeno", null, Ct)));
            Assert.False(await UseAvisosAsync(provider, s => s.LeerAsync("Ajeno", all[0].Id, Ct)));
            var reads = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => UseAvisosAsync(provider, s => s.LeerAsync(OwnerRefund, all[0].Id, Ct))));
            Assert.All(reads, result => Assert.True(result));
            Assert.Single(await UseAvisosAsync(provider, s => s.BandejaAsync(OwnerRefund, true, Ct)));
            Assert.Equal(all.Skip(1).Select(a => a.Id),
                (await UseAvisosAsync(provider, s => s.BandejaAsync(OwnerRefund, false, Ct))).Select(a => a.Id));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var emails = await db.CorreosTramite.Select(x => new { x.Aviso.ExpedienteId, x.Aviso.Tipo, x.Aviso.DestinatarioId }).ToListAsync();
            Assert.Equal(expected.Where(x => x.Item2 is not (TipoAvisoTramite.SolicitudRegistrada or TipoAvisoTramite.DevolucionDenegada)).Order(),
                emails.Select(x => (x.ExpedienteId, x.Tipo)).Order());
            Assert.All(emails, x => Assert.Equal(OwnerRefund, x.DestinatarioId));
            Assert.Empty(provider.GetRequiredService<CorreoTramitePrueba>().Envios);
        }, comunicaciones: true);

    [LocalDbFact]
    public Task CommunicationsMilestonesCatchUpOnlyOpenRequestsAndUseCurrentAuthorizedStaff() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string worker = "comunicaciones-trabajador";
            const string signer = "comunicaciones-firmante";
            const string admin = "comunicaciones-supervisor";
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddPersonAsync(provider, admin, PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos);
            await AddPersonAsync(provider, "admin-sin-concesion", PortalPolicies.Administrador, null);
            Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct)));
            var assigned = (await PayForAttentionAsync(provider, "com-owner-worker", acts[0])).ExpedienteId;
            Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, false, Ct)));
            var unassigned = (await PayForAttentionAsync(provider, "com-owner-queue", acts[1])).ExpedienteId;
            await AddOriginalAsync(provider, acts[2], OriginalDecision.VerificarApto);
            var prepared = (await PayForAttentionAsync(provider, "com-owner-sign", acts[2])).ExpedienteId;
            await AddOriginalAsync(provider, acts[3], OriginalDecision.VerificarApto);
            var closed = (await PayForAttentionAsync(provider, "com-owner-closed", acts[3])).ExpedienteId;
            var row = await ReadEmissionAsync(provider, closed);
            Assert.True((await SignAsync(provider, signer, Command(row))).Exito);
            var closesLater = (await PayForAttentionAsync(provider, "com-owner-closes-later", acts[3])).ExpedienteId;
            var deadline = (await ReadAsync(provider, assigned)).PlazoHastaUtc;
            clock.Advance(TimeSpan.FromHours(24));
            var tick = await Task.WhenAll(ReviewCommunicationsAsync(provider), ReviewCommunicationsAsync(provider));
            Assert.Equal(4, tick.Sum());
            var closingRow = await ReadEmissionAsync(provider, closesLater);
            Assert.True((await SignAsync(provider, signer, Command(closingRow))).Exito);
            clock.Advance(TimeSpan.FromHours(24));
            Assert.Equal(6, await ReviewCommunicationsAsync(provider));
            Assert.Equal(0, await ReviewCommunicationsAsync(provider));

            var supervisor = await UseAvisosAsync(provider, s => s.BandejaAsync(admin, null, Ct, institucional: true));
            var expected = new[] { assigned, unassigned, prepared }
                .SelectMany(id => new[] { (id, TipoAvisoTramite.Alerta36), (id, TipoAvisoTramite.Vencimiento48) })
                .Concat([(unassigned, TipoAvisoTramite.Alerta24), (unassigned, TipoAvisoTramite.ColaSinTrabajador)]);
            Assert.Equal(expected.Order(), supervisor.Select(a => (a.ExpedienteId, a.Tipo)).Order());
            Assert.All(supervisor, a =>
            {
                Assert.Equal(admin, a.DestinatarioId);
                Assert.Equal(AmbitoAvisoTramite.Supervisor, a.Ambito);
            });
            var workerAlerts = await UseAvisosAsync(provider, s => s.BandejaAsync(worker, null, Ct, institucional: true));
            Assert.Equal(3, workerAlerts.Count);
            Assert.All(workerAlerts, a => Assert.Equal(assigned, a.ExpedienteId));
            var signerAlerts = await UseAvisosAsync(provider, s => s.BandejaAsync(signer, null, Ct, institucional: true));
            Assert.Equal(3, signerAlerts.Count);
            Assert.All(signerAlerts, a => Assert.Equal(prepared, a.ExpedienteId));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Single(await db.AvisosTramite.Where(a => a.ExpedienteId == closesLater && a.Ambito == AmbitoAvisoTramite.Responsable).ToListAsync(),
                a => a.Tipo == TipoAvisoTramite.Alerta24);
            Assert.Empty(await UseAvisosAsync(provider, s => s.BandejaAsync("admin-sin-concesion", null, Ct, institucional: true)));
            Assert.Equal(deadline, (await ReadAsync(provider, assigned)).PlazoHastaUtc);
        }, comunicaciones: true);

    [CommunicationsMailpitFact]
    public Task CommunicationsMailpitReceivesMinimalOperationalEmailAfterCommittedPayment() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string owner = "comunicaciones-mailpit";
            var email = $"avisos-{Guid.NewGuid():N}@example.test";
            await AddPersonAsync(provider, owner, PortalPolicies.Ciudadano, null);
            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var user = await identity.Users.SingleAsync(x => x.Id == owner);
            user.Email = email;
            user.EmailConfirmed = true;
            await identity.SaveChangesAsync();
            var expediente = (await PayForAttentionAsync(provider, owner, acts[0])).ExpedienteId;
            Assert.True(await DispatchOneAsync(provider));
            Assert.False(await DispatchOneAsync(provider));
            using var inbox = new HttpClient { BaseAddress = MailpitPruebas.Bandeja };
            using var summaries = await inbox.GetFromJsonAsync<JsonDocument>("/api/v1/messages", Ct);
            var match = Assert.Single(summaries!.RootElement.GetProperty("messages").EnumerateArray(), message =>
                message.GetProperty("Subject").GetString() == "MiPartida Digital · Aviso de trámite" &&
                message.GetProperty("To").EnumerateArray().Any(recipient => recipient.GetProperty("Address").GetString() == email));
            Assert.Equal(0, match.GetProperty("Attachments").GetInt32());
            var id = Uri.EscapeDataString(match.GetProperty("ID").GetString()!);
            using var message = await inbox.GetFromJsonAsync<JsonDocument>($"/api/v1/message/{id}", Ct);
            var texto = message!.RootElement.GetProperty("Text").GetString()!;
            var html = message.RootElement.GetProperty("HTML").GetString()!;
            Assert.StartsWith("Se confirmó el pago simulado de tu solicitud. Consulta el portal.", texto);
            Assert.Contains("http://localhost", texto);
            Assert.Contains("href=\"http://localhost/\"", html);
            Assert.DoesNotContain(expediente.ToString(), texto + html);
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Equal(EstadoCorreoTramite.Aceptado, (await db.CorreosTramite.SingleAsync(Ct)).Estado);
            Assert.Contains(await db.AuditoriaLogs.Where(a => a.ExpedienteId == expediente).ToListAsync(Ct), x => x.CodigoError == "SMTP_ACEPTADO");
        }, comunicaciones: true, mailpit: true);

    [LocalDbFact]
    public Task CommunicationsRevalidatesDirectAccessReadAndCountAfterReassignmentAndRevocation() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string first = "alertas-responsable-inicial";
            const string second = "alertas-responsable-relevo";
            const string admin = "alertas-reasignacion";
            const string owner = "alertas-ciudadano";
            await AddPersonAsync(provider, first, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, second, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, admin, PortalPolicies.Administrador, PortalPolicies.ReasignarExpediente);
            Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(first, true, Ct)));
            var id = (await PayForAttentionAsync(provider, owner, acts[0])).ExpedienteId;
            clock.Advance(TimeSpan.FromHours(24));
            Assert.Equal(1, await ReviewCommunicationsAsync(provider));
            var original = Assert.Single(await AvisosInstitucionalesAsync(provider, first));
            Assert.Equal(original.Id, (await UseAvisosAsync(provider, s => s.ConsultarAsync(first, original.Id, true, Ct)))?.Id);
            Assert.Equal(1, await UseAvisosAsync(provider, s => s.NoLeidosAsync(first, true, Ct)));
            var work = Assert.Single(await UseAttentionAsync(provider, s => s.BandejaAsync(first, Ct)));
            Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(second, true, Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, s =>
                s.ReasignarAsync(admin, id, work.Revision, second, "Relevo ficticio", Guid.NewGuid(), Ct)));
            await AssertOcultoAsync(first, original.Id);
            Assert.Equal(1, (await Task.WhenAll(ReviewCommunicationsAsync(provider), ReviewCommunicationsAsync(provider))).Sum());
            var replacement = Assert.Single(await AvisosInstitucionalesAsync(provider, second));
            Assert.NotEqual(original.Id, replacement.Id);
            Assert.True(await UseAvisosAsync(provider, s => s.LeerAsync(second, replacement.Id, Ct, institucional: true)));
            Assert.Equal(0, await UseAvisosAsync(provider, s => s.NoLeidosAsync(second, true, Ct)));

            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var account = await identity.Users.SingleAsync(x => x.Id == second);
            account.LockoutEnabled = true;
            account.LockoutEnd = clock.GetUtcNow().AddHours(1);
            await identity.SaveChangesAsync();
            await AssertOcultoAsync(second, replacement.Id);
            account.LockoutEnd = null;
            identity.UserClaims.Remove(await identity.UserClaims.SingleAsync(x => x.UserId == second && x.ClaimValue == PortalPolicies.AtenderExpediente));
            await identity.SaveChangesAsync();
            await AssertOcultoAsync(second, replacement.Id);
            Assert.Equal(0, await ReviewCommunicationsAsync(provider));
            Assert.Equal(2, await db.AvisosTramite.CountAsync(x => x.ExpedienteId == id && x.Tipo == TipoAvisoTramite.Alerta24));
            Assert.Equal(2, (await UseAvisosAsync(provider, s => s.BandejaAsync(owner, null, Ct))).Count);
            Assert.Empty(await AvisosInstitucionalesAsync(provider, owner));

            async Task AssertOcultoAsync(string actor, Guid aviso)
            {
                Assert.Empty(await AvisosInstitucionalesAsync(provider, actor));
                Assert.Equal(0, await UseAvisosAsync(provider, s => s.NoLeidosAsync(actor, true, Ct)));
                Assert.Null(await UseAvisosAsync(provider, s => s.ConsultarAsync(actor, aviso, true, Ct)));
                Assert.False(await UseAvisosAsync(provider, s => s.LeerAsync(actor, aviso, Ct, institucional: true)));
            }
        }, comunicaciones: true);

    [LocalDbFact]
    public Task CommunicationsRecoversSupervisorObligationsWithoutRepeatingResponsibleOrAlertingClosedRequests() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string worker = "escalamiento-responsable";
            const string signer = "escalamiento-firmante";
            const string admin = "escalamiento-supervisor";
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddPersonAsync(provider, admin, PortalPolicies.Administrador, null);
            Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct)));
            var active = (await PayForAttentionAsync(provider, "escalamiento-activo", acts[0])).ExpedienteId;
            await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarApto);
            var closes = (await PayForAttentionAsync(provider, "escalamiento-cierre", acts[1])).ExpedienteId;
            var deadline = (await ReadAsync(provider, active)).PlazoHastaUtc;
            clock.Advance(TimeSpan.FromHours(48));
            Assert.Equal(6, await ReviewCommunicationsAsync(provider));
            Assert.Equal(3, (await AvisosInstitucionalesAsync(provider, worker)).Count);
            Assert.Empty(await AvisosInstitucionalesAsync(provider, admin));
            var emission = await ReadEmissionAsync(provider, closes);
            Assert.True((await SignAsync(provider, signer, Command(emission))).Exito);

            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var grant = new Microsoft.AspNetCore.Identity.IdentityUserClaim<string>
                { UserId = admin, ClaimType = PortalPolicies.TipoPermiso, ClaimValue = PortalPolicies.SupervisarPlazos };
            identity.UserClaims.Add(grant);
            await identity.SaveChangesAsync();
            var reviews = await Task.WhenAll(ReviewCommunicationsAsync(provider), ReviewCommunicationsAsync(provider));
            Assert.Equal(2, reviews.Sum());
            var escalations = await AvisosInstitucionalesAsync(provider, admin);
            Assert.Equal(new[] { TipoAvisoTramite.Alerta36, TipoAvisoTramite.Vencimiento48 }, escalations.Select(x => x.Tipo).Order());
            Assert.All(escalations, x => Assert.Equal(active, x.ExpedienteId));
            Assert.Equal(3, (await AvisosInstitucionalesAsync(provider, worker)).Count);
            Assert.Equal(deadline, (await ReadAsync(provider, active)).PlazoHastaUtc);
            identity.UserClaims.Remove(grant);
            await identity.SaveChangesAsync();
            Assert.Empty(await AvisosInstitucionalesAsync(provider, admin));
            Assert.Null(await UseAvisosAsync(provider, s => s.ConsultarAsync(admin, escalations[0].Id, true, Ct)));
            Assert.False(await UseAvisosAsync(provider, s => s.LeerAsync(admin, escalations[0].Id, Ct, institucional: true)));
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Equal(2, await db.AvisosTramite.CountAsync(x => x.Ambito == AmbitoAvisoTramite.Supervisor && x.ExpedienteId == active));
            Assert.False(await db.AvisosTramite.AnyAsync(x => x.Ambito == AmbitoAvisoTramite.Supervisor && x.ExpedienteId == closes));
        }, comunicaciones: true);

    private static Task<List<AvisoTramite>> AvisosInstitucionalesAsync(ServiceProvider provider, string actor) =>
        UseAvisosAsync(provider, s => s.BandejaAsync(actor, null, Ct, institucional: true));

    [LocalDbFact]
    public Task CommunicationsSmtpRetriesAtOneAndFiveMinutesAndSurvivesUncertainRestart() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "correo-operativo";
            await AddPersonAsync(provider, owner, PortalPolicies.Ciudadano, null);
            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var user = await identity.Users.SingleAsync(u => u.Id == owner);
            user.Email = "notificaciones@example.test";
            user.EmailConfirmed = true;
            await identity.SaveChangesAsync();
            var expediente = (await PayForAttentionAsync(provider, owner, acts[0])).ExpedienteId;
            var transport = provider.GetRequiredService<CorreoTramitePrueba>();
            transport.Respuestas.Enqueue(() => IdentityMailResult.Failed);
            transport.Respuestas.Enqueue(() => IdentityMailResult.Uncertain);
            transport.Respuestas.Enqueue(() => IdentityMailResult.Failed);
            Assert.True(await DispatchOneAsync(provider));
            Assert.False(await DispatchOneAsync(provider));
            clock.Advance(TimeSpan.FromMinutes(1));
            var dispatches = await Task.WhenAll(DispatchOneAsync(provider), DispatchOneAsync(provider));
            Assert.Single(dispatches, result => result);
            clock.Advance(TimeSpan.FromMinutes(4));
            Assert.False(await DispatchOneAsync(provider));
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.True(await DispatchOneAsync(provider));
            Assert.False(await DispatchOneAsync(provider));
            Assert.Equal(3, transport.Envios.Count);
            var original = (await UseAvisosAsync(provider, s => s.BandejaAsync(owner, null, Ct))).Single(x => x.Tipo == TipoAvisoTramite.PagoConfirmado);
            Assert.All(transport.Envios, x => Assert.Equal(original.Correlacion, x.Correlation));

            await PayForAttentionAsync(provider, owner, acts[1]);
            transport.Respuestas.Enqueue(() => throw new InvalidOperationException("Fin simulado del proceso"));
            transport.Respuestas.Enqueue(() => IdentityMailResult.Accepted);
            await Assert.ThrowsAsync<InvalidOperationException>(() => DispatchOneAsync(provider));
            Assert.False(await DispatchOneAsync(provider));
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.True(await DispatchOneAsync(provider));
            Assert.True(await DispatchOneAsync(provider));
            Assert.False(await DispatchOneAsync(provider));
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var rows = await db.CorreosTramite.AsNoTracking().ToListAsync();
            Assert.Contains(rows, x => x.Estado == EstadoCorreoTramite.FalloDefinitivo && x.Intentos == 3);
            Assert.Contains(rows, x => x.Estado == EstadoCorreoTramite.Aceptado && x.Intentos == 2);
            Assert.Contains(await db.AuditoriaLogs.AsNoTracking().ToListAsync(), x => x.CodigoError == "RESERVA_VENCIDA");
            Assert.Contains(expediente, await SlotsAsync(provider, owner));
        }, comunicaciones: true);

    private static async Task<T> UseAvisosAsync<T>(ServiceProvider provider, Func<AvisosOperativos, Task<T>> run)
    {
        await using var scope = provider.CreateAsyncScope();
        return await run(scope.ServiceProvider.GetRequiredService<AvisosOperativos>());
    }

    private static async Task<int> ReviewCommunicationsAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<HitosComunicaciones>().RevisarAsync(Ct);
    }

    private static async Task<bool> DispatchOneAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DespachoCorreoTramite>().ProcesarUnoAsync(Ct);
    }

    private sealed class CorreoTramitePrueba : ICorreoOperativo
    {
        internal ConcurrentQueue<Func<IdentityMailResult>> Respuestas { get; } = new();
        internal ConcurrentQueue<(TipoAvisoTramite Tipo, Guid Correlation)> Envios { get; } = new();

        public Task<IdentityMailResult> EnviarAsync(string destinatario, TipoAvisoTramite tipo, Guid correlacion, CancellationToken ct)
        {
            Assert.Equal("notificaciones@example.test", destinatario);
            Envios.Enqueue((tipo, correlacion));
            Assert.True(Respuestas.TryDequeue(out var respuesta));
            return Task.FromResult(respuesta!());
        }
    }

    private sealed class CommunicationsMailpitFactAttribute : FactAttribute
    {
        public CommunicationsMailpitFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("PARTIDAS_RUN_LOCALDB_REQUEST_TEST") != "1" ||
                Environment.GetEnvironmentVariable("PARTIDAS_RUN_MAILPIT_TEST") != "1")
                Skip = "Requiere LocalDB desechable y Mailpit temporal en loopback.";
        }
    }
}
