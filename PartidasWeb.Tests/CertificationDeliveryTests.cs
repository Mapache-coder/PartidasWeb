using System.Security.Cryptography;
using System.Net;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf;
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
        var aprobada = new DateTimeOffset(2026, 12, 3, 1, 30, 45, TimeSpan.Zero);
        using var result = new PdfEmisionSimulada().Crear(source, url, new("María Núñez Sumaq", aprobada, code));
        Assert.Equal(originalHash, SHA256.HashData(bytes));
        using var pdf = PdfReader.Open(result, PdfDocumentOpenMode.Import);
        Assert.Equal(2, pdf.PageCount);
        Assert.Equal(PdfEmisionSimulada.Leyenda, pdf.Info.Title);
        var cover = pdf.Pages[1];
        var texto = TextoConstancia(cover);
        Assert.Contains(PdfEmisionSimulada.Leyenda, texto);
        Assert.Contains("María Núñez Sumaq", texto);
        Assert.Contains("Aprobación de la firma simulada", texto);
        Assert.Contains("02/12/2026 20:30:45 UTC-05:00", texto);
        Assert.Contains(code, texto);
        Assert.Equal(pdf.Pages[0].MediaBox, cover.MediaBox);
        Assert.False(pdf.Pages[0].Elements.ContainsKey("/UserUnit"));
        Assert.False(cover.Elements.ContainsKey("/UserUnit"));
        var originalText = Encoding.ASCII.GetString(pdf.Pages[0].Contents.Elements.GetDictionary(0)!.Stream!.UnfilteredValue);
        Assert.Contains("ORIGINAL-PRUEBA", originalText);
        Assert.Equal(url.AbsoluteUri, LeerQr(cover));
        var enlace = Assert.Single(cover.Annotations.Cast<PdfDictionary>());
        Assert.Equal("/Link", enlace.Elements.GetName("/Subtype"));
        Assert.Equal(url.AbsoluteUri, enlace.Elements.GetDictionary("/A")!.Elements.GetString("/URI"));
        Assert.True(enlace.Elements.GetRectangle("/Rect").Width > 0);
    }

    [Fact]
    public void CertifiedMultipagePdfKeepsOrderSizesRotationAndContent()
    {
        using var corpus = new PdfDocument { Version = 16 };
        var tamaños = new (double Ancho, double Alto, int Rotacion, string? Unidad)[]
        {
            (612d, 792d, 0, "2.123456789"), (780d, 460d, 90, "75000"), (470d, 710d, 180, null)
        };
        for (var i = 0; i < tamaños.Length; i++)
        {
            using var bytes = new MemoryStream(RegistryUniquenessSqlTests.DemoPdf($"PAGINA-{i}"));
            using var documento = PdfReader.Open(bytes, PdfDocumentOpenMode.Import);
            var pagina = corpus.AddPage(documento.Pages[0]);
            var (ancho, alto, rotacion, unidad) = tamaños[i];
            pagina.Width = PdfSharp.Drawing.XUnit.FromPoint(ancho);
            pagina.Height = PdfSharp.Drawing.XUnit.FromPoint(alto);
            pagina.Rotate = rotacion;
            pagina.Elements["/CropBox"] = new PdfLiteral("[10.12345 12 410.987654 430]");
            if (unidad is not null)
                pagina.Elements["/UserUnit"] = new PdfLiteral(unidad);
        }
        using var input = new MemoryStream();
        corpus.Save(input, false);
        input.Position = 0;
        using var original = PdfReader.Open(input, PdfDocumentOpenMode.Import);
        input.Position = 0;
        var destino = new Uri("https://cert.example.test/MesaPartes/Validar?codigo=ref-opaca");
        using var resultado = new PdfEmisionSimulada().Crear(input, destino, new("Nombre institucional", DateTimeOffset.UnixEpoch, "ref-opaca"));
        using var final = PdfReader.Open(resultado, PdfDocumentOpenMode.Import);
        Assert.Equal(original.PageCount + 1, final.PageCount);
        Assert.True(final.Version >= 16);
        for (var i = 0; i < original.PageCount; i++)
        {
            Assert.Equal(original.Pages[i].MediaBox, final.Pages[i].MediaBox);
            Assert.Equal(original.Pages[i].CropBox, final.Pages[i].CropBox);
            Assert.Equal(original.Pages[i].Rotate, final.Pages[i].Rotate);
            Assert.Equal(original.Pages[i].Elements.ContainsKey("/UserUnit"), final.Pages[i].Elements.ContainsKey("/UserUnit"));
            Assert.Equal(original.Pages[i].Elements.GetReal("/UserUnit"), final.Pages[i].Elements.GetReal("/UserUnit"));
            Assert.Equal(original.Pages[i].Contents.Elements.GetDictionary(0)!.Stream!.UnfilteredValue,
                final.Pages[i].Contents.Elements.GetDictionary(0)!.Stream!.UnfilteredValue);
        }
        Assert.Equal(destino.AbsoluteUri, LeerQr(final.Pages[original.PageCount]));
    }

    [Fact]
    public void CertifiedSingleRotatedPageKeepsScaleOnBothFaces()
    {
        using var input = new MemoryStream(PdfConUnidad("2.5", 90));
        var url = new Uri("https://cert.example.test/MesaPartes/Validar?codigo=ref-opaca");
        using var output = new PdfEmisionSimulada().Crear(input, url, new("Firmante de prueba", DateTimeOffset.UnixEpoch, "ref-opaca"));
        using var pdf = PdfReader.Open(output, PdfDocumentOpenMode.Import);
        var original = pdf.Pages[0];
        var constancia = pdf.Pages[1];
        Assert.True(pdf.Version >= 16);
        Assert.Equal(90, original.Rotate);
        Assert.Equal(2.5, original.Elements.GetReal("/UserUnit"));
        Assert.Equal(2.5, constancia.Elements.GetReal("/UserUnit"));
        Assert.Equal(original.MediaBox.Height, constancia.MediaBox.Width);
        Assert.Equal(original.MediaBox.Width, constancia.MediaBox.Height);
        Assert.Equal(url.AbsoluteUri, LeerQr(constancia));
    }

    internal static byte[] PdfConUnidad(string unidad, int rotacion = 0)
    {
        using var bytes = new MemoryStream(RegistryUniquenessSqlTests.DemoPdf("ORIGINAL-CON-UNIDAD"));
        using var original = PdfReader.Open(bytes, PdfDocumentOpenMode.Import);
        using var pdf = new PdfDocument { Version = 16 };
        var pagina = pdf.AddPage(original.Pages[0]);
        pagina.Rotate = rotacion;
        pagina.Elements["/UserUnit"] = new PdfLiteral(unidad);
        using var salida = new MemoryStream();
        pdf.Save(salida, closeStream: false);
        return salida.ToArray();
    }

    internal static string LeerQr(PdfPage cover)
    {
        var image = cover.Elements.GetDictionary("/Resources")!.Elements.GetDictionary("/XObject")!.Elements.GetDictionary("/QR")!;
        var gray = image.Stream!.UnfilteredValue;
        var bitmap = new RGBLuminanceSource(gray, image.Elements.GetInteger("/Width"), image.Elements.GetInteger("/Height"),
            RGBLuminanceSource.BitmapFormat.Gray8);
        return new ZXing.QrCode.QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(bitmap))).Text;
    }

    internal static string TextoConstancia(PdfPage pagina)
    {
        // The fixture uses one Unicode typeface throughout the constancy.
        var recursos = pagina.Elements.GetDictionary("/Resources")!.Elements.GetDictionary("/Font")!;
        var fuentes = recursos.Elements.Keys.Select(k => recursos.Elements.GetDictionary(k)!);
        var mapa = new Dictionary<int, string>();
        foreach (var fuente in fuentes)
        {
            var cmap = Encoding.ASCII.GetString(fuente.Elements.GetDictionary("/ToUnicode")!.Stream!.UnfilteredValue);
            foreach (Match grupo in Regex.Matches(cmap, @"beginbfchar(.*?)endbfchar", RegexOptions.Singleline))
            foreach (Match par in Regex.Matches(grupo.Groups[1].Value, @"<([\dA-Fa-f]+)>\s*<([\dA-Fa-f]+)>"))
                mapa[Hex(par.Groups[1].Value)] = Encoding.BigEndianUnicode.GetString(Convert.FromHexString(par.Groups[2].Value));
            foreach (Match grupo in Regex.Matches(cmap, @"beginbfrange(.*?)endbfrange", RegexOptions.Singleline))
            foreach (Match rango in Regex.Matches(grupo.Groups[1].Value, @"<([\dA-Fa-f]+)>\s*<([\dA-Fa-f]+)>\s*<([\dA-Fa-f]+)>"))
            {
                var inicio = Hex(rango.Groups[1].Value);
                for (var glyph = inicio; glyph <= Hex(rango.Groups[2].Value); glyph++)
                    mapa[glyph] = char.ConvertFromUtf32(Hex(rango.Groups[3].Value) + glyph - inicio);
            }
        }

        var texto = new StringBuilder();
        for (var i = 0; i < pagina.Contents.Elements.Count; i++)
        {
            var comandos = Encoding.ASCII.GetString(pagina.Contents.Elements.GetDictionary(i)!.Stream!.UnfilteredValue);
            foreach (Match tirada in Regex.Matches(comandos, @"(<[\dA-Fa-f\s]+>|\[[^\]]+\])\s*T[Jj]"))
            {
                foreach (Match tramo in Regex.Matches(tirada.Groups[1].Value, @"<([\dA-Fa-f\s]+)>"))
                {
                    var codigos = Regex.Replace(tramo.Groups[1].Value, @"\s+", "");
                    foreach (var glyph in codigos.Chunk(4))
                        texto.Append(mapa.GetValueOrDefault(Hex(new string(glyph)), "?"));
                }
                texto.Append(' ');
            }
        }
        return texto.ToString();
    }

    private static int Hex(string valor) => int.Parse(valor, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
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
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await using (var portal = new SecurityWorkflowTests.Portal { LocalDbConnection = db.Database.GetConnectionString() })
            {
                await portal.InitializeWithExistingDataAsync();
                Directory.CreateDirectory(portal.RegistryFolder);
                var copia = Path.Combine(portal.RegistryFolder, Path.GetFileName(path));
                await File.WriteAllBytesAsync(copia, bytes, Ct);
                using var documento = PdfReader.Open(new MemoryStream(bytes), PdfDocumentOpenMode.Import);
                var constancia = documento.Pages[documento.PageCount - 1];
                var qr = new Uri(CertificationPdfTests.LeerQr(constancia));
                var enlace = Assert.Single(constancia.Annotations.Cast<PdfDictionary>());
                Assert.Equal(qr.AbsoluteUri, enlace.Elements.GetDictionary("/A")!.Elements.GetString("/URI"));
                using var visitante = portal.Client();
                using var verificacion = await visitante.GetAsync("/MesaPartes/Validar" + qr.Query, Ct);
                Assert.Equal(HttpStatusCode.OK, verificacion.StatusCode);
                Assert.Equal("text/html", verificacion.Content.Headers.ContentType?.MediaType);
                var publico = WebUtility.HtmlDecode(await verificacion.Content.ReadAsStringAsync(Ct));
                Assert.Contains("Emisión publicada · Modo SIMULADO.", publico);
                Assert.DoesNotContain("propietario-emision", publico);
                Assert.DoesNotContain(published.HashFinal!, publico);
                Assert.DoesNotContain("/Certificacion/Descargar", publico);
            }
            bytes[15] ^= 1;
            await File.WriteAllBytesAsync(path, bytes, Ct);
            Assert.Null(await UseCertAsync(provider, service => service.DescargarAsync("propietario-emision", id, Ct)));
            Assert.False(await UseCertAsync(provider, service => service.VerificarPublicaAsync(published.CodigoPublico, Ct)));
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

    [LocalDbFact]
    public Task CertificationReassignsDisabledSignerAndNotifiesSupervisorOnceWhileWaiting() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string titular = "espera-relevo";
            const string anterior = "firmante-original";
            const string reemplazo = "firmante-sustituto";
            await AddPersonAsync(provider, anterior, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddPersonAsync(provider, "supervisor", PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos);
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, titular, acts[0])).ExpedienteId;
            var inicial = await ReadEmissionAsync(provider, id);
            var plazo = (await ReadAsync(provider, id)).PlazoHastaUtc;
            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var user = await identity.Users.SingleAsync(x => x.Id == anterior);
            user.MunicipalDeshabilitado = true;
            await identity.SaveChangesAsync();
            Assert.Empty(await UseCertAsync(provider, x => x.BandejaAsync(anterior, Ct)));
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, anterior, Command(inicial))).Codigo);
            await Task.WhenAll(DispatchCertificationAsync(provider), DispatchCertificationAsync(provider));

            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Single(await db.AvisosTramite.Where(x => x.ExpedienteId == id && x.Tipo == TipoAvisoTramite.FirmaSinRelevo &&
                x.DestinatarioId == "supervisor" && x.Ambito == AmbitoAvisoTramite.Supervisor).ToListAsync());
            Assert.Equal(anterior, (await ReadEmissionAsync(provider, id)).FirmanteId);
            Assert.Contains(id, await SlotsAsync(provider, titular));

            clock.Advance(TimeSpan.FromHours(1));
            await AddPersonAsync(provider, reemplazo, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await Task.WhenAll(DispatchCertificationAsync(provider), DispatchCertificationAsync(provider));
            var reasignada = await ReadEmissionAsync(provider, id);
            Assert.Equal(reemplazo, reasignada.FirmanteId);
            Assert.Equal(inicial.Id, reasignada.Id);
            Assert.Equal(inicial.OriginalId, reasignada.OriginalId);
            Assert.Equal(inicial.RevisionPreparacion, reasignada.RevisionPreparacion);
            Assert.Equal(plazo, (await ReadAsync(provider, id)).PlazoHastaUtc);
            Assert.Single(await db.AuditoriaLogs.Where(x => x.ExpedienteId == id && x.CodigoError == "FIRMANTE_RELEVADO").ToListAsync());
        }, administracion: true);

    [LocalDbFact]
    public Task CertificationRecoversSameAttemptConcurrentlyAfterSignerPermissionRevoked() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string titular = "recuperacion-relevo";
            const string anterior = "firmante-original";
            const string reemplazo = "firmante-sustituto";
            await AddPersonAsync(provider, anterior, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, titular, acts[0])).ExpedienteId;
            var cmd = Command(await ReadEmissionAsync(provider, id));
            var plazo = (await ReadAsync(provider, id)).PlazoHastaUtc;
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_RelevoPublicacion CHECK ([Estado] <> 'Publicada')");
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, anterior, cmd));
            var pendiente = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.ArchivoVerificado, pendiente.Estado);

            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await identity.UserClaims.Where(x => x.UserId == anterior && x.ClaimValue == PortalPolicies.FirmarEmisionSimulada).ExecuteDeleteAsync();
            await AddPersonAsync(provider, reemplazo, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_RelevoPublicacion");
            await Task.WhenAll(DispatchCertificationAsync(provider), DispatchCertificationAsync(provider));
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await SignAsync(provider, anterior, cmd)).Codigo);
            Assert.Equal("RECUPERACION_REQUERIDA", (await SignAsync(provider, reemplazo, cmd with { Clave = Guid.NewGuid() })).Codigo);
            Assert.Equal(cmd.Clave, Assert.Single(await UseCertAsync(provider, x => x.BandejaAsync(reemplazo, Ct))).ClaveAprobacion);
            Assert.Contains(id, await SlotsAsync(provider, titular));
            var resultados = await Task.WhenAll(SignAsync(provider, reemplazo, cmd), SignAsync(provider, reemplazo, cmd));
            Assert.All(resultados, x => Assert.True(x.Exito, x.Codigo));

            var publicada = await ReadEmissionAsync(provider, id);
            Assert.Equal(pendiente.Id, publicada.Id);
            Assert.Equal(pendiente.ClaveAprobacion, publicada.ClaveAprobacion);
            Assert.Equal(pendiente.CorrelacionAprobacion, publicada.CorrelacionAprobacion);
            Assert.Equal(pendiente.ArchivoRef, publicada.ArchivoRef);
            Assert.Equal(pendiente.HashFinal, publicada.HashFinal);
            Assert.Equal(plazo, (await ReadAsync(provider, id)).PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, titular));
            var eventos = await db.AuditoriaLogs.Where(x => x.ExpedienteId == id && x.Operacion == "M05.Certificacion").ToListAsync();
            Assert.Single(eventos, x => x.CodigoError == "APROBACION_SIMULADA");
            Assert.Single(eventos, x => x.CodigoError == "FIRMANTE_RELEVADO");
            Assert.Single(eventos, x => x.CodigoError == "EMISION_PUBLICADA");
        }, administracion: true);

    private static async Task DispatchCertificationAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CertificacionSimulada>().AsignarPendientesAsync(Guid.NewGuid(), Ct);
    }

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
