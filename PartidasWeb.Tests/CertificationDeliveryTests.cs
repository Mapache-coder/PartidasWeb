using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using PdfSharp.Pdf.IO;
using Xunit;
using ZXing;
using ZXing.Common;

namespace PartidasWeb.Tests;

public sealed class CertificationPdfTests
{
    [Fact]
    public void CertifiedPdfPreservesOriginalPageAndDecodesEmbeddedQr()
    {
        var bytes = RegistryUniquenessSqlTests.DemoPdf("ORIGINAL-PRUEBA");
        var originalHash = SHA256.HashData(bytes);
        using var source = new MemoryStream(bytes);
        const string code = "f67a75c4b41745999991a590d531bdf1";
        var url = new CertificacionOptions { UrlPublicaBase = "https://example.test/demo" }.UrlVerificacion(code)!;
        Assert.Equal($"https://example.test/demo/MesaPartes/Validar?codigo={code}", url.AbsoluteUri);
        Assert.Null(new CertificacionOptions { UrlPublicaBase = "http://example.test/demo" }.UrlVerificacion(code));
        using var result = new PdfEmisionSimulada().Crear(source, url);
        Assert.Equal(originalHash, SHA256.HashData(bytes));
        using var pdf = PdfReader.Open(result, PdfDocumentOpenMode.Import);
        Assert.Equal(2, pdf.PageCount);
        Assert.Equal(PdfEmisionSimulada.Leyenda, pdf.Info.Title);
        var cover = pdf.Pages[0];
        var coverText = Encoding.ASCII.GetString(cover.Contents.Elements.GetDictionary(0)!.Stream!.UnfilteredValue);
        var legend = Encoding.Latin1.GetBytes(PdfEmisionSimulada.Leyenda.Replace('—', '\u0097'));
        Assert.Contains($"<{Convert.ToHexString(legend)}> Tj", coverText);
        Assert.Contains("/QR Do", coverText);
        var originalText = Encoding.ASCII.GetString(pdf.Pages[1].Contents.Elements.GetDictionary(0)!.Stream!.UnfilteredValue);
        Assert.Contains("ORIGINAL-PRUEBA", originalText);
        var image = cover.Elements.GetDictionary("/Resources")!.Elements.GetDictionary("/XObject")!.Elements.GetDictionary("/QR")!;
        var gray = image.Stream!.UnfilteredValue;
        var bitmap = new RGBLuminanceSource(gray, image.Elements.GetInteger("/Width"), image.Elements.GetInteger("/Height"),
            RGBLuminanceSource.BitmapFormat.Gray8);
        Assert.Equal(url.AbsoluteUri, new ZXing.QrCode.QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(bitmap))).Text);
    }
}

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task CertificationPublishesOnceAndRestrictsAccessAndIntegrity() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string signer = "firmante";
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddPersonAsync(provider, "sin-permiso", PortalPolicies.Firmante, null);
            await AddPersonAsync(provider, "otro-firmante", PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, "propietario-emision", acts[0])).ExpedienteId;
            var fila = await ReadEmissionAsync(provider, id);
            Assert.Equal(signer, fila.FirmanteId);
            Assert.False(await UseCertAsync(provider, service => service.VerificarPublicaAsync(fila.CodigoPublico, Ct)));
            var command = Command(fila);
            Assert.Empty(await UseCertAsync(provider, service => service.BandejaAsync("sin-permiso", Ct)));
            Assert.Single(await UseCertAsync(provider, service => service.BandejaAsync(signer, Ct)));
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, "otro-firmante", command)).Codigo);
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, "sin-permiso", command)).Codigo);
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, signer, command with { RevisionOriginal = Guid.NewGuid() })).Codigo);
            await using (var preview = await UseCertAsync(provider, service => service.PrevisualizarAsync(signer, command, Guid.NewGuid(), Ct)))
                Assert.NotNull(preview);

            var outcomes = await Task.WhenAll(SignAsync(provider, signer, command), SignAsync(provider, signer, command));
            Assert.All(outcomes, x => Assert.True(x.Exito, x.Codigo));
            Assert.True((await SignAsync(provider, signer, command)).Exito);
            var published = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.Publicada, published.Estado);
            Assert.Equal("SIMULADO", published.Modo);
            Assert.Empty(await SlotsAsync(provider, "propietario-emision"));
            var solicitud = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.Entregado, solicitud.Expediente.Estado);
            Assert.Equal(clock.GetUtcNow().AddHours(48), solicitud.PlazoHastaUtc);
            Assert.Null(await UseCertAsync(provider, service => service.DescargarAsync("ajeno", id, Ct)));
            Assert.True(await UseCertAsync(provider, service => service.VerificarPublicaAsync(published.CodigoPublico, Ct)));
            Assert.False(await UseCertAsync(provider, service => service.VerificarPublicaAsync("otro", Ct)));
            await using (var own = await UseCertAsync(provider, service => service.DescargarAsync("propietario-emision", id, Ct)))
            {
                Assert.NotNull(own);
                Assert.Equal(published.HashFinal, Convert.ToHexString(await SHA256.HashDataAsync(own!, Ct)));
            }
            var root = provider.GetRequiredService<RegistryCatalogOptions>().PrivateRoot!;
            var path = Path.Combine(root, $"{published.ArchivoRef:N}.pdf");
            var bytes = await File.ReadAllBytesAsync(path, Ct);
            bytes[15] ^= 1;
            await File.WriteAllBytesAsync(path, bytes, Ct);
            Assert.Null(await UseCertAsync(provider, service => service.DescargarAsync("propietario-emision", id, Ct)));
            Assert.False(await UseCertAsync(provider, service => service.VerificarPublicaAsync(published.CodigoPublico, Ct)));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Single(await db.EmisionesSimuladas.Where(x => x.ExpedienteId == id).ToListAsync());
            Assert.Equal(1, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE ExpedienteId = {id} AND Tipo = 'Publicacion'").SingleAsync());
            var auditoria = await db.AuditoriaLogs.Where(x => x.ExpedienteId == id && x.Operacion == "M05.Certificacion").ToListAsync();
            Assert.Single(auditoria, x => x.CodigoError == "APROBACION_SIMULADA");
            Assert.Single(auditoria, x => x.CodigoError == "EMISION_PUBLICADA");
            Assert.All(auditoria, x => Assert.NotEqual(Guid.Empty, x.CorrelationId));
        }, certificacion: true);

    [LocalDbFact]
    public Task CertificationRecoversAfterStorageAndSqlFailureWithoutReleasingSlotEarly() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string signer = "firmante";
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, "recuperacion", acts[0])).ExpedienteId;
            var cmd = Command(await ReadEmissionAsync(provider, id));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_CertArchivo CHECK ([Estado] <> 'ArchivoVerificado')");
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, signer, cmd));
            Assert.Equal(EstadoEmisionSimulada.Reservada, (await ReadEmissionAsync(provider, id)).Estado);
            Assert.Contains(id, await SlotsAsync(provider, "recuperacion"));
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_CertArchivo");
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_CertPublicacion CHECK ([Estado] <> 'Publicada')");
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, signer, cmd));
            var ready = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.ArchivoVerificado, ready.Estado);
            Assert.Contains(id, await SlotsAsync(provider, "recuperacion"));
            Assert.False(await UseCertAsync(provider, service => service.VerificarPublicaAsync(ready.CodigoPublico, Ct)));
            Assert.Equal(EstadoExpediente.Preparacion, (await ReadAsync(provider, id)).Expediente.Estado);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_CertPublicacion");
            var root = provider.GetRequiredService<RegistryCatalogOptions>().PrivateRoot!;
            File.Delete(Path.Combine(root, $"{ready.ArchivoRef:N}.pdf"));
            Assert.True((await SignAsync(provider, signer, cmd)).Exito);
            var final = await ReadEmissionAsync(provider, id);
            Assert.NotEqual(ready.ArchivoRef, final.ArchivoRef);
            Assert.Equal(ready.CodigoPublico, final.CodigoPublico);
            Assert.Empty(await SlotsAsync(provider, "recuperacion"));
        }, certificacion: true);

    [LocalDbFact]
    public Task CertificationBlocksPreparerAndRevalidatesOriginalOnRetry() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string worker = "preparador";
            const string signer = "firmante";
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct));
            var id = (await PayForAttentionAsync(provider, "revalidar", acts[0])).ExpedienteId;
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var workerTask = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x => x.PrepararExistenteAsync(worker, id, workerTask.Revision, Guid.NewGuid(), Ct)));
            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            identity.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = worker, RoleId = PortalPolicies.Firmante });
            identity.UserClaims.Add(new Microsoft.AspNetCore.Identity.IdentityUserClaim<string>
                { UserId = worker, ClaimType = PortalPolicies.TipoPermiso, ClaimValue = PortalPolicies.FirmarEmisionSimulada });
            await identity.SaveChangesAsync();
            await UseCertAsync(provider, async x => { await x.AsignarPendientesAsync(Guid.NewGuid(), Ct); return true; });
            var fila = await ReadEmissionAsync(provider, id);
            Assert.Equal(signer, fila.FirmanteId);
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, worker, Command(fila))).Codigo);
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_CertPublicacion CHECK ([Estado] <> 'Publicada')");
            var cmd = Command(fila);
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, signer, cmd));
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_CertPublicacion");
            var registry = scope.ServiceProvider.GetRequiredService<RegistryOriginals>();
            Assert.Equal(OriginalResult.Success, await registry.ReviewAsync(acts[0], fila.OriginalId, fila.RevisionOriginal,
                OriginalDecision.Observar, "Original no apto", "fixture", Ct));
            Assert.Equal("PREPARACION_NO_VIGENTE", (await SignAsync(provider, signer, cmd)).Codigo);
            Assert.Equal(EstadoEmisionSimulada.Invalidada, (await ReadEmissionAsync(provider, id)).Estado);
            Assert.Contains(id, await SlotsAsync(provider, "revalidar"));
            Assert.False(await UseCertAsync(provider, service => service.VerificarPublicaAsync(fila.CodigoPublico, Ct)));
        }, certificacion: true);

    private static async Task<T> UseCertAsync<T>(ServiceProvider provider, Func<CertificacionSimulada, Task<T>> op)
    {
        await using var scope = provider.CreateAsyncScope();
        return await op(scope.ServiceProvider.GetRequiredService<CertificacionSimulada>());
    }

    private static async Task<EmisionSimulada> ReadEmissionAsync(ServiceProvider provider, Guid id)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>()
            .EmisionesSimuladas.AsNoTracking().SingleAsync(x => x.ExpedienteId == id);
    }

    private static Task<ResultadoFirma> SignAsync(ServiceProvider provider, string signer, ComandoFirma command) =>
        UseCertAsync(provider, service => service.FirmarAsync(signer, command, Guid.NewGuid(), Ct));

    private static ComandoFirma Command(EmisionSimulada fila) =>
        new(fila.ExpedienteId, fila.RevisionPreparacion, fila.RevisionOriginal, Guid.NewGuid());
}
