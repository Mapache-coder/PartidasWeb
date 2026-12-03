using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task PaidRequestRoutesAptOriginalAndQueuesPhysicalAndUnfit() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarNoApto);
            var direct = (await PayForAttentionAsync(provider, "ruta-directa", acts[0])).ExpedienteId;
            var unfit = (await PayForAttentionAsync(provider, "ruta-manual", acts[1])).ExpedienteId;
            var physical = (await PayForAttentionAsync(provider, "ruta-manual", acts[2])).ExpedienteId;
            var uncertain = (await PayForAttentionAsync(provider, "ruta-incierta", acts[3], AccionSatV2.SimularCobroIncierto)).ExpedienteId;
            var unpaid = (await CreateAsync(provider, "sin-pago", acts[3])).ExpedienteId!.Value;
            await UseAttentionAsync(provider, s => s.DespacharAsync(Guid.NewGuid(), Ct));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var tasks = await db.AtencionesPagadas.AsNoTracking().ToDictionaryAsync(x => x.ExpedienteId);
            Assert.Equal(3, tasks.Count);
            Assert.Equal(EstadoAtencionPagada.Preparada, tasks[direct].Estado);
            Assert.Equal(EstadoAtencionPagada.Cola, tasks[unfit].Estado);
            Assert.Equal(EstadoAtencionPagada.Cola, tasks[physical].Estado);
            Assert.False(tasks.ContainsKey(uncertain));
            Assert.False(tasks.ContainsKey(unpaid));
            var service = scope.ServiceProvider.GetRequiredService<AtencionPagadaService>();
            var prepared = Assert.IsType<DocumentoPreparado>(await service.ObtenerPreparadoAsync(direct, Ct));
            Assert.Equal(acts[0], prepared.ActaId);
            Assert.Equal(64, prepared.Sha256.Length);
            Assert.Equal(clock.GetUtcNow().AddHours(48), (await ReadAsync(provider, direct)).PlazoHastaUtc);
            Assert.Contains(await db.AuditoriaLogs.ToListAsync(), x => x.ExpedienteId == direct &&
                x.Operacion == "M03.Atencion.PREPARADA" && x.CorrelationId != Guid.Empty);
            Assert.Equal(5, await db.ActasRegistrales.CountAsync());
        }, atencion: true);

    [LocalDbFact]
    public Task PaidRequestDispatchAndReassignmentSerializeAndPreservePriority() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddPersonAsync(provider, "worker-a", PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, "worker-b", PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, "worker-c", PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, "admin", PortalPolicies.Administrador, PortalPolicies.ReasignarExpediente);
            await AddPersonAsync(provider, "admin-sin-concesion", PortalPolicies.Administrador, null);
            var oldest = (await PayForAttentionAsync(provider, "cola", acts[0])).ExpedienteId;
            clock.Advance(TimeSpan.FromMinutes(1));
            var middle = (await PayForAttentionAsync(provider, "cola", acts[1])).ExpedienteId;
            clock.Advance(TimeSpan.FromMinutes(1));
            var newest = (await PayForAttentionAsync(provider, "cola", acts[2])).ExpedienteId;
            await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync("worker-a", true, Ct));
            await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync("worker-b", true, Ct));
            var results = await Task.WhenAll(
                UseAttentionAsync(provider, s => s.DespacharAsync(Guid.NewGuid(), Ct)),
                UseAttentionAsync(provider, s => s.DespacharAsync(Guid.NewGuid(), Ct)));
            Assert.Equal(3, results.Sum());
            var a = await UseAttentionAsync(provider, s => s.BandejaAsync("worker-a", Ct));
            var b = Assert.Single(await UseAttentionAsync(provider, s => s.BandejaAsync("worker-b", Ct)));
            Assert.Equal(new[] { oldest, newest }, a.Select(x => x.Id));
            Assert.Equal(middle, b.Id);
            Assert.Equal(b.Pago.AddHours(24), b.Hito24);
            Assert.Equal(b.Pago.AddHours(36), b.Hito36);

            clock.Advance(TimeSpan.FromMinutes(1));
            var lowerLoad = (await PayForAttentionAsync(provider, "cola-segunda", acts[0])).ExpedienteId;
            Assert.Contains(await UseAttentionAsync(provider, s => s.BandejaAsync("worker-b", Ct)), x => x.Id == lowerLoad);
            clock.Advance(TimeSpan.FromMinutes(1));
            var longestIdle = (await PayForAttentionAsync(provider, "cola-segunda", acts[1])).ExpedienteId;
            Assert.Contains(await UseAttentionAsync(provider, s => s.BandejaAsync("worker-a", Ct)), x => x.Id == longestIdle);

            await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync("worker-c", true, Ct));
            Assert.Equal(OriginalResult.Missing, await UseAttentionAsync(provider, s => s.ReasignarAsync(
                "admin-sin-concesion", oldest, a[0].Revision, "worker-b", "motivo", Guid.NewGuid(), Ct)));
            Assert.Equal(OriginalResult.Invalid, await UseAttentionAsync(provider, s => s.ReasignarAsync(
                "admin", oldest, a[0].Revision, "worker-b", " ", Guid.NewGuid(), Ct)));
            var moves = await Task.WhenAll(
                UseAttentionAsync(provider, s => s.ReasignarAsync("admin", oldest, a[0].Revision, "worker-b", "Cambio de turno", Guid.NewGuid(), Ct)),
                UseAttentionAsync(provider, s => s.ReasignarAsync("admin", oldest, a[0].Revision, "worker-c", "Cambio de turno", Guid.NewGuid(), Ct)));
            Assert.Single(moves, x => x == OriginalResult.Success);
            Assert.Single(moves, x => x == OriginalResult.Conflict);
            Assert.Null((await UseAttentionAsync(provider, s => s.DetalleAsync("worker-a", oldest, Ct))).Tarea);
            Assert.Equal(a[0].Vence, (await ReadAsync(provider, oldest)).PlazoHastaUtc);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var record = Assert.Single(await db.HistorialAtencion.Where(x => x.Operacion == "REASIGNADA").ToListAsync());
            Assert.Equal("admin", record.ActorId);
            Assert.Equal("Cambio de turno", record.Motivo);
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var claim = await identity.UserClaims.SingleAsync(x => x.UserId == record.TrabajadorId &&
                x.ClaimValue == PortalPolicies.AtenderExpediente);
            identity.UserClaims.Remove(claim);
            await identity.SaveChangesAsync();
            Assert.Null((await UseAttentionAsync(provider, s => s.DetalleAsync(record.TrabajadorId!, oldest, Ct))).Tarea);
            Assert.Empty(await UseAttentionAsync(provider, s => s.BandejaAsync(record.TrabajadorId!, Ct)));
        }, atencion: true);

    [LocalDbFact]
    public Task PreparedPdfRevalidatesActualBytesAndRecoversInvalidVersions() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            var ids = new Guid[4];
            var originals = new DocumentoPreparado[4];
            for (var i = 0; i < ids.Length; i++)
            {
                await AddOriginalAsync(provider, acts[i], OriginalDecision.VerificarApto);
                ids[i] = (await PayForAttentionAsync(provider, $"preparado-{i}", acts[i])).ExpedienteId;
                originals[i] = Assert.IsType<DocumentoPreparado>(
                    await UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(ids[i], Ct)));
                Assert.NotEqual(Guid.Empty, originals[i].RevisionOriginal);
                Assert.NotEqual(Guid.Empty, originals[i].RevisionPreparacion);
            }

            await using (var scope = provider.CreateAsyncScope())
            {
                var registry = scope.ServiceProvider.GetRequiredService<RegistryOriginals>();
                var observed = originals[0];
                Assert.Equal(OriginalResult.Success, await registry.ReviewAsync(observed.ActaId, observed.OriginalId,
                    observed.RevisionOriginal, OriginalDecision.Observar, "Observación ficticia", "ficticio", Ct));
            }
            await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarApto);
            var root = provider.GetRequiredService<RegistryCatalogOptions>().PrivateRoot!;
            File.Delete(Path.Combine(root, $"{originals[2].ReferenciaPrivada:N}.pdf"));
            var changed = Path.Combine(root, $"{originals[3].ReferenciaPrivada:N}.pdf");
            var bytes = await File.ReadAllBytesAsync(changed, Ct);
            bytes[15] ^= 1;
            await File.WriteAllBytesAsync(changed, bytes, Ct);

            var checks = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
            for (var i = 0; i < ids.Length; i++)
            {
                Assert.Null(await UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(ids[i], Ct, checks[i])));
                var status = await ReadAsync(provider, ids[i]);
                Assert.Equal(EstadoExpediente.ColaTrabajador, status.Expediente.Estado);
                Assert.Equal(clock.GetUtcNow().AddHours(48), status.PlazoHastaUtc);
                Assert.Contains(ids[i], await SlotsAsync(provider, $"preparado-{i}"));
            }
            await using (var scope = provider.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
                var result = await db.AuditoriaLogs.Where(x => checks.Contains(x.CorrelationId)).ToListAsync();
                Assert.Equal(4, result.Count);
                Assert.All(result, x => Assert.Equal(ResultadoAuditoria.Rechazo, x.Resultado));
                Assert.Equal(2, result.Count(x => x.CodigoError == "ORIGINAL_NO_VIGENTE_O_NO_APTO"));
                Assert.Equal(2, result.Count(x => x.CodigoError == "PDF_NO_RECUPERABLE_O_ALTERADO"));
                Assert.Equal(4, await db.HistorialAtencion.CountAsync(x => x.Operacion == "PREPARACION_INVALIDADA"));
                Assert.Equal(4, await db.CobrosSatV2.CountAsync());
            }

            await AddPersonAsync(provider, "review-recovery", PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync("review-recovery", true, Ct));
            await UseAttentionAsync(provider, s => s.DespacharAsync(Guid.NewGuid(), Ct));
            var task = Assert.Single(await UseAttentionAsync(provider, s => s.BandejaAsync("review-recovery", Ct)), x => x.Id == ids[0]);
            var repaired = RegistryUniquenessSqlTests.DemoPdf("RECUPERADO");
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, s => s.CargarAsync("review-recovery", task.Id, task.Revision, Form(repaired), Ct)));
            var details = await UseAttentionAsync(provider, s => s.DetalleAsync("review-recovery", task.Id, Ct));
            var latest = details.Versiones[0];
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, s => s.RevisarAsync("review-recovery", task.Id,
                task.Revision, new(latest.Id, latest.Revision, OriginalDecision.VerificarApto, null, true, true, true), Guid.NewGuid(), Ct)));
            var next = Assert.IsType<DocumentoPreparado>(await UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(task.Id, Ct)));
            Assert.NotEqual(originals[0].OriginalId, next.OriginalId);
            Assert.Equal(latest.Id, next.OriginalId);
        }, atencion: true);

    [LocalDbFact]
    public Task PreparedPdfProtectsAgainstConcurrentObservationAndDuplicateInvalidation() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, "revision-concurrente", acts[0])).ExpedienteId;
            var document = Assert.IsType<DocumentoPreparado>(await UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(id, Ct)));
            await using var observer = provider.CreateAsyncScope();
            var db = observer.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await using (var write = await db.Database.BeginTransactionAsync(Ct))
            {
                var reg = observer.ServiceProvider.GetRequiredService<RegistryOriginals>();
                Assert.Equal(OriginalResult.Success, await reg.ReviewAsync(acts[0], document.OriginalId, document.RevisionOriginal,
                    OriginalDecision.Observar, "Observación concurrente", "ficticio", Ct));
                var first = UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(id, Ct));
                var second = UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(id, Ct));
                try
                {
                    await Task.Delay(150, Ct);
                    Assert.False(first.IsCompleted);
                    Assert.False(second.IsCompleted);
                }
                finally
                {
                    await write.CommitAsync(Ct);
                }
                Assert.All(await Task.WhenAll(first, second), x => Assert.Null(x));
            }
            Assert.Equal(1, await db.HistorialAtencion.AsNoTracking()
                .CountAsync(x => x.ExpedienteId == id && x.Operacion == "PREPARACION_INVALIDADA"));
            Assert.Equal(clock.GetUtcNow().AddHours(48), (await ReadAsync(provider, id)).PlazoHastaUtc);
        }, atencion: true);

    [LocalDbFact]
    public Task PaidRequestPdfReviewUsesAssignedWorkerAndImmutableVerifiedContent() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddPersonAsync(provider, "reviewer", PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, "reviewer-otro", PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await UseAttentionAsync(provider, s => s.CambiarDisponibilidadAsync("reviewer", true, Ct));
            var id = (await PayForAttentionAsync(provider, "pdf", acts[0])).ExpedienteId;
            var task = Assert.Single(await UseAttentionAsync(provider, s => s.BandejaAsync("reviewer", Ct)));
            Assert.Equal(id, task.Id);
            var bytes = RegistryUniquenessSqlTests.DemoPdf("ENSAYO");
            Assert.Equal(OriginalResult.Missing, await UseAttentionAsync(provider, s => s.CargarAsync("reviewer-otro", id, task.Revision, Form(bytes), Ct)));
            Assert.Equal(OriginalResult.Conflict, await UseAttentionAsync(provider, s => s.CargarAsync("reviewer", id, Guid.NewGuid(), Form(bytes), Ct)));
            Assert.Equal(OriginalResult.Invalid, await UseAttentionAsync(provider, s => s.CargarAsync("reviewer", id, task.Revision, Form("%PDF-1.7\n%%EOF"u8.ToArray()), Ct)));
            Assert.Equal(OriginalResult.Invalid, await UseAttentionAsync(provider, s => s.CargarAsync("reviewer", id, task.Revision, Form(new byte[1025]), Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, s => s.CargarAsync("reviewer", id, task.Revision, Form(bytes), Ct)));
            var version = Assert.Single((await UseAttentionAsync(provider, s => s.DetalleAsync("reviewer", id, Ct))).Versiones);
            Assert.Equal(OriginalResult.Missing, (await UseAttentionAsync(provider, s => s.DescargarAsync("reviewer-otro", id, version.Id, Ct))).Result);
            var downloaded = await UseAttentionAsync(provider, s => s.DescargarAsync("reviewer", id, version.Id, Ct));
            Assert.Equal(OriginalResult.Success, downloaded.Result);
            await using (var content = downloaded.Content!)
            {
                using var copy = new MemoryStream();
                await content.CopyToAsync(copy);
                Assert.Equal(bytes, copy.ToArray());
            }
            var review = new RevisionDigital(version.Id, version.Revision, OriginalDecision.VerificarApto, null, true, true, false);
            Assert.Equal(OriginalResult.Invalid, await UseAttentionAsync(provider, s => s.RevisarAsync("reviewer", id, task.Revision, review, Guid.NewGuid(), Ct)));
            Assert.Equal(OriginalResult.Conflict, await UseAttentionAsync(provider, s => s.RevisarAsync("reviewer", id, task.Revision, review with { RevisionOriginal = Guid.NewGuid(), Corresponde = true }, Guid.NewGuid(), Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, s => s.RevisarAsync("reviewer", id, task.Revision, review with { Corresponde = true }, Guid.NewGuid(), Ct)));
            var prepared = Assert.IsType<DocumentoPreparado>(await UseAttentionAsync(provider, s => s.ObtenerPreparadoAsync(id, Ct)));
            Assert.Equal(version.Id, prepared.OriginalId);
            Assert.Empty(await UseAttentionAsync(provider, s => s.BandejaAsync("reviewer", Ct)));
            Assert.Equal(task.Vence, (await ReadAsync(provider, id)).PlazoHastaUtc);
            var files = provider.GetRequiredService<PrivateRegistryFiles>();
            await using var another = new MemoryStream(RegistryUniquenessSqlTests.DemoPdf("OTRO"));
            await Assert.ThrowsAnyAsync<IOException>(() => files.WriteAsync(prepared.ReferenciaPrivada, another, Ct));
            await using var verified = await files.OpenVerifiedAsync(prepared.ReferenciaPrivada, prepared.Sha256, prepared.Bytes, Ct);
            Assert.NotEmpty(await new StreamReader(verified).ReadToEndAsync(Ct));
        }, atencion: true);

    private static FormFile Form(byte[] bytes) => new(new MemoryStream(bytes), 0, bytes.Length, "pdf", "prueba.pdf");

    private static async Task<T> UseAttentionAsync<T>(ServiceProvider provider, Func<AtencionPagadaService, Task<T>> run)
    {
        await using var scope = provider.CreateAsyncScope();
        return await run(scope.ServiceProvider.GetRequiredService<AtencionPagadaService>());
    }

    private static async Task<OrdenSatVista> PayForAttentionAsync(ServiceProvider provider, string person, Guid act,
        AccionSatV2 action = AccionSatV2.Cobrar)
    {
        var id = (await CreateAsync(provider, person, act)).ExpedienteId!.Value;
        var order = (await EmitirAsync(provider, person, id, Guid.NewGuid())).Orden!;
        return Assert.IsType<OrdenSatVista>((await OperarAsync(provider, Operacion(order, action))).Orden);
    }

    private static async Task AddPersonAsync(ServiceProvider provider, string id, string role, string? permission)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        if (!await db.Roles.AnyAsync(x => x.Id == role))
            db.Roles.Add(new IdentityRole { Id = role, Name = role, NormalizedName = role.ToUpperInvariant() });
        db.Users.Add(new ApplicationUser { Id = id, UserName = id, NormalizedUserName = id.ToUpperInvariant() });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = role });
        if (permission is not null)
            db.UserClaims.Add(new IdentityUserClaim<string> { UserId = id, ClaimType = PortalPolicies.TipoPermiso, ClaimValue = permission });
        await db.SaveChangesAsync();
    }

    private static async Task AddOriginalAsync(ServiceProvider provider, Guid act, OriginalDecision decision)
    {
        await using var scope = provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RegistryOriginals>();
        using var bytes = new MemoryStream(RegistryUniquenessSqlTests.DemoPdf("PRUEBA"));
        Assert.Equal(OriginalResult.Success, await service.UploadAsync(act, bytes, "Fixture", "ficticio", Ct));
        var item = (await service.ListAsync(act, Ct)).First();
        Assert.Equal(OriginalResult.Success, await service.ReviewAsync(act, item.Id, item.Revision, decision, "Revisión ficticia", "ficticio", Ct));
    }

    private sealed class AtencionTestEnvironment : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "Testing";
        public string WebRootPath { get; set; } = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
