using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Controllers;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;
using PdfSharp.Pdf.IO;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task CertificateInvalidPageUnitReturnsDocumentToReviewWithoutPublishing() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string firmante = "firmante-escala";
            await AddPersonAsync(provider, firmante, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await using var scope = provider.CreateAsyncScope();
            var originals = scope.ServiceProvider.GetRequiredService<RegistryOriginals>();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            foreach (var (acta, unidad) in acts.Take(2).Zip(new[] { "0", "75001" }))
            {
                using var bytes = new MemoryStream(CertificationPdfTests.PdfConUnidad(unidad));
                Assert.Equal(OriginalResult.Success, await originals.UploadAsync(acta, bytes, "Fixture", "ficticio", Ct));
                var original = Assert.Single(await originals.ListAsync(acta, Ct));
                Assert.Equal(OriginalResult.Success, await originals.ReviewAsync(acta, original.Id,
                    original.Revision, OriginalDecision.VerificarApto, null, "ficticio", Ct));
                var id = (await PayForAttentionAsync(provider, "ciudadano-escala", acta)).ExpedienteId;
                var plazo = await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == id).Select(x => x.PlazoHastaUtc).SingleAsync();
                var pendiente = await ReadEmissionAsync(provider, id);

                Assert.Equal("UNIDAD_PAGINA_NO_ADMITIDA", (await SignAsync(provider, firmante, Command(pendiente))).Codigo);
                var rechazada = await ReadEmissionAsync(provider, id);
                Assert.Equal(EstadoEmisionSimulada.Invalidada, rechazada.Estado);
                Assert.Null(rechazada.PublicadaUtc);
                Assert.Null(rechazada.ArchivoRef);
                Assert.False(await UseCertAsync(provider, x => x.VerificarPublicaAsync(pendiente.CodigoPublico, Ct)));
                Assert.Equal(EstadoOriginal.Observado, (await originals.ListAsync(acta, Ct)).Single().Estado);
                Assert.Equal(EstadoAtencionPagada.Cola, await db.AtencionesPagadas.Where(x => x.ExpedienteId == id)
                    .Select(x => x.Estado).SingleAsync());
                Assert.True(await db.SolicitudesCiudadanas.AnyAsync(x => x.ExpedienteId == id && x.PagoConfirmadoUtc != null &&
                    x.Cupo != null && x.PlazoHastaUtc == plazo));
            }
        }, administracion: true);

    [LocalDbFact]
    public Task CertificateRepairsUnpublishedPdfMissingPageUnitDuringRetry() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string firmante = "firmante-escala-reintento";
            const string propietario = "ciudadano-escala-reintento";
            await AddPersonAsync(provider, firmante, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await using var scope = provider.CreateAsyncScope();
            var originals = scope.ServiceProvider.GetRequiredService<RegistryOriginals>();
            using var bytes = new MemoryStream(CertificationPdfTests.PdfConUnidad("2.5"));
            Assert.Equal(OriginalResult.Success, await originals.UploadAsync(acts[0], bytes, "Fixture", "ficticio", Ct));
            var original = Assert.Single(await originals.ListAsync(acts[0], Ct));
            Assert.Equal(OriginalResult.Success, await originals.ReviewAsync(acts[0], original.Id,
                original.Revision, OriginalDecision.VerificarApto, null, "ficticio", Ct));
            var id = (await PayForAttentionAsync(provider, propietario, acts[0])).ExpedienteId;
            var pendiente = await ReadEmissionAsync(provider, id);
            var comando = Command(pendiente);
            var ahora = clock.GetUtcNow();
            var correlacion = Guid.NewGuid();
            var referencia = Guid.NewGuid();
            var url = new Uri($"https://cert.example.test/MesaPartes/Validar?codigo={pendiente.CodigoPublico}");
            using var sinUnidad = new MemoryStream(RegistryUniquenessSqlTests.DemoPdf("COPIA-PENDIENTE-SIN-UNIDAD"));
            using var previo = new PdfEmisionSimulada().Crear(sinUnidad, url, new("Firmante de prueba", ahora, pendiente.CodigoPublico));
            var files = scope.ServiceProvider.GetRequiredService<PrivateRegistryFiles>();
            var archivo = await files.WriteAsync(referencia, previo, Ct, durable: true);
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.EmisionesSimuladas SET Estado = 'ArchivoVerificado', ClaveAprobacion = {comando.Clave},
                    AprobadaUtc = {ahora}, CorrelacionAprobacion = {correlacion}, IdentidadFirmantePdf = 'Firmante de prueba',
                    ArchivoRef = {referencia}, HashFinal = {archivo.Hash}, Bytes = {archivo.Bytes}
                WHERE Id = {pendiente.Id}
                """);

            var resultados = await Task.WhenAll(SignAsync(provider, firmante, comando), SignAsync(provider, firmante, comando));
            Assert.All(resultados, x => Assert.True(x.Exito, x.Codigo));
            var publicada = await ReadEmissionAsync(provider, id);
            Assert.NotEqual(referencia, publicada.ArchivoRef);
            Assert.Equal(pendiente.CodigoPublico, publicada.CodigoPublico);
            Assert.Equal(ahora, publicada.AprobadaUtc);
            await using var resultado = await UseCertAsync(provider, x => x.DescargarAsync(propietario, id, Ct));
            Assert.NotNull(resultado);
            Assert.Equal(publicada.HashFinal, Convert.ToHexString(await SHA256.HashDataAsync(resultado, Ct)));
            resultado.Position = 0;
            using var final = PdfReader.Open(resultado, PdfDocumentOpenMode.Import);
            Assert.Equal(2.5, final.Pages[0].Elements.GetReal("/UserUnit"));
            Assert.Equal(2.5, final.Pages[1].Elements.GetReal("/UserUnit"));
            Assert.EndsWith($"?codigo={pendiente.CodigoPublico}", CertificationPdfTests.LeerQr(final.Pages[1]));
        }, administracion: true);

    [LocalDbFact]
    public Task CertificateImprovementFreezesApproverAndApprovalTimeAcrossRecovery() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string original = "firmante-inicial";
            const string relevo = "firmante-relevo";
            const string propietario = "ciudadano-constancia";
            await AddPersonAsync(provider, original, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await using var scope = provider.CreateAsyncScope();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var autor = await identity.Users.SingleAsync(x => x.Id == original);
            autor.NombreCompleto = "María Ñusta Sumaq";
            await identity.SaveChangesAsync();
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, propietario, acts[0])).ExpedienteId;
            var cmd = Command(await ReadEmissionAsync(provider, id));
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_Constancia CHECK ([Estado] <> 'Publicada')");
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, original, cmd));
            var pendiente = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.ArchivoVerificado, pendiente.Estado);
            Assert.Equal("María Ñusta Sumaq", pendiente.IdentidadFirmantePdf);
            var instante = clock.GetUtcNow();
            Assert.Equal(instante, pendiente.AprobadaUtc);
            autor.NombreCompleto = "Nombre reemplazado";
            autor.MunicipalDeshabilitado = true;
            await identity.SaveChangesAsync();
            await AddPersonAsync(provider, relevo, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            clock.Advance(TimeSpan.FromHours(2));
            await DispatchCertificationAsync(provider);
            var root = provider.GetRequiredService<RegistryCatalogOptions>().PrivateRoot!;
            File.Delete(Path.Combine(root, $"{pendiente.ArchivoRef:N}.pdf"));
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_Constancia");
            var resultados = await Task.WhenAll(SignAsync(provider, relevo, cmd), SignAsync(provider, relevo, cmd));
            Assert.All(resultados, x => Assert.True(x.Exito, x.Codigo));
            var publicada = await ReadEmissionAsync(provider, id);
            Assert.Equal(relevo, publicada.FirmanteId);
            Assert.Equal(pendiente.IdentidadFirmantePdf, publicada.IdentidadFirmantePdf);
            Assert.Equal(pendiente.CodigoPublico, publicada.CodigoPublico);
            Assert.Equal(instante, publicada.AprobadaUtc);
            Assert.Equal(clock.GetUtcNow(), publicada.PublicadaUtc);
            Assert.NotEqual(pendiente.ArchivoRef, publicada.ArchivoRef);
            await using var archivo = await UseCertAsync(provider, x => x.DescargarAsync(propietario, id, Ct));
            Assert.NotNull(archivo);
            Assert.Equal(publicada.HashFinal, Convert.ToHexString(await SHA256.HashDataAsync(archivo, Ct)));
            archivo.Position = 0;
            using var pdf = PdfReader.Open(archivo, PdfDocumentOpenMode.Import);
            var texto = CertificationPdfTests.TextoConstancia(pdf.Pages[pdf.PageCount - 1]);
            Assert.Contains("María Ñusta Sumaq", texto);
            Assert.Contains("01/12/2026 19:00:00 UTC-05:00", texto);
            Assert.DoesNotContain("Nombre reemplazado", texto);
        }, administracion: true);

    [LocalDbFact]
    public Task CertificateImprovementPreservesHistoricalPdfAndQrAcrossSchemaUpgrade() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string firmante = "firmante-historico";
            const string propietario = "propietario-historico";
            await AddPersonAsync(provider, firmante, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, propietario, acts[0])).ExpedienteId;
            var preexistente = await ReadEmissionAsync(provider, id);
            var cmd = Command(preexistente);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var ahora = clock.GetUtcNow();
            var correlacion = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.EmisionesSimuladas SET Estado = 'Reservada', ClaveAprobacion = {cmd.Clave},
                    AprobadaUtc = {ahora}, CorrelacionAprobacion = {correlacion}
                WHERE Id = {preexistente.Id}
                """);
            Assert.True((await SignAsync(provider, firmante, cmd)).Exito);
            var vigente = await ReadEmissionAsync(provider, id);
            Assert.Null(vigente.IdentidadFirmantePdf);
            var path = Path.Combine(provider.GetRequiredService<RegistryCatalogOptions>().PrivateRoot!, $"{vigente.ArchivoRef:N}.pdf");
            var bytes = await File.ReadAllBytesAsync(path, Ct);
            using (var pdf = PdfReader.Open(new MemoryStream(bytes), PdfDocumentOpenMode.Import))
                Assert.EndsWith($"?codigo={vigente.CodigoPublico}", CertificationPdfTests.LeerQr(pdf.Pages[0]));
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261203145623_RegistryParticipantsV2");
            await migrator.MigrateAsync();
            Assert.True((await SignAsync(provider, firmante, cmd)).Exito);
            Assert.True(await UseCertAsync(provider, x => x.VerificarPublicaAsync(vigente.CodigoPublico, Ct)));
            await using var descarga = await UseCertAsync(provider, x => x.DescargarAsync(propietario, id, Ct));
            Assert.NotNull(descarga);
            using var salida = new MemoryStream();
            await descarga.CopyToAsync(salida, Ct);
            Assert.Equal(bytes, salida.ToArray());
            Assert.Equal(vigente.HashFinal, (await ReadEmissionAsync(provider, id)).HashFinal);

            await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarApto);
            var nueva = (await PayForAttentionAsync(provider, propietario, acts[1])).ExpedienteId;
            Assert.True((await SignAsync(provider, firmante, Command(await ReadEmissionAsync(provider, nueva)))).Exito);
            var actual = await ReadEmissionAsync(provider, nueva);
            Assert.StartsWith("Identificador institucional ", actual.IdentidadFirmantePdf);
            Assert.DoesNotContain(firmante, actual.IdentidadFirmantePdf);
        }, administracion: true);

    [LocalDbFact]
    public Task CertificateImprovementPreviewChecksLiveAssignmentAndReturnsPrivateInlinePdf() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string worker = "preparador-previa";
            const string signer = "firmante-previa";
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct));
            var id = (await PayForAttentionAsync(provider, "cuenta-previa", acts[0])).ExpedienteId;
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var tarea = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider,
                x => x.PrepararExistenteAsync(worker, id, tarea.Revision, Guid.NewGuid(), Ct)));
            await DispatchCertificationAsync(provider);
            var emision = await ReadEmissionAsync(provider, id);
            var cmd = Command(emision);
            Assert.Null(await UseCertAsync(provider, x => x.PrevisualizarAsync(worker, cmd, Guid.NewGuid(), Ct)));
            Assert.Null(await UseCertAsync(provider, x => x.PrevisualizarAsync(signer,
                cmd with { RevisionOriginal = Guid.NewGuid() }, Guid.NewGuid(), Ct)));
            var ajeno = await UseAttentionAsync(provider, x => x.DescargarAsync(signer, id, emision.OriginalId, Ct));
            Assert.Equal(OriginalResult.Missing, ajeno.Result);

            async Task AbrirAsync(string actor, bool esFirmante)
            {
                await using var scope = provider.CreateAsyncScope();
                var services = scope.ServiceProvider;
                var http = new DefaultHttpContext { RequestServices = services, User = new ClaimsPrincipal(
                    new ClaimsIdentity([new(ClaimTypes.NameIdentifier, actor)], "fixture")) };
                var accion = esFirmante ? "Original" : "Pdf";
                http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new ControllerActionDescriptor
                {
                    ControllerName = esFirmante ? "Certificacion" : "Atencion", ActionName = accion
                }), accion));
                var accessor = services.GetRequiredService<IHttpContextAccessor>();
                accessor.HttpContext = http;
                try
                {
                    var cuenta = services.GetRequiredService<PortalAccount>();
                    RequestDelegate operacion = async context =>
                    {
                        IActionResult respuesta;
                        if (esFirmante)
                            respuesta = await new CertificacionController(services.GetRequiredService<CertificacionSimulada>(), cuenta)
                            { ControllerContext = new ControllerContext { HttpContext = context } }
                            .Original(id, emision.RevisionPreparacion, emision.RevisionOriginal, Ct);
                        else
                            respuesta = await new AtencionController(services.GetRequiredService<AtencionPagadaService>(), cuenta)
                            { ControllerContext = new ControllerContext { HttpContext = context } }.Pdf(id, emision.OriginalId, Ct);
                        var fichero = Assert.IsType<FileStreamResult>(respuesta);
                        await using var stream = fichero.FileStream;
                        Assert.Equal("application/pdf", fichero.ContentType);
                        Assert.StartsWith("inline", context.Response.Headers.ContentDisposition.ToString());
                        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"].ToString());
                        Assert.Equal("frame-ancestors 'same-origin'", context.Response.Headers["Content-Security-Policy"].ToString());
                    };
                    await new PortalAuditMiddleware(operacion, provider.GetRequiredService<PortalAuditWriter>()).InvokeAsync(http);
                }
                finally { accessor.HttpContext = null; }
            }

            await AbrirAsync(worker, esFirmante: false);
            await AbrirAsync(signer, esFirmante: true);
            Assert.Equal(EstadoEmisionSimulada.Pendiente, (await ReadEmissionAsync(provider, id)).Estado);
            await using var revision = provider.CreateAsyncScope();
            var identity = revision.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await identity.UserClaims.Where(x => x.UserId == worker || x.UserId == signer).ExecuteDeleteAsync();
            Assert.Equal(OriginalResult.Missing,
                (await UseAttentionAsync(provider, x => x.DescargarAsync(worker, id, emision.OriginalId, Ct))).Result);
            Assert.Null(await UseCertAsync(provider, x => x.PrevisualizarAsync(signer, cmd, Guid.NewGuid(), Ct)));
            var db = revision.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Equal(2, await db.AuditoriaLogs.CountAsync(x => x.ExpedienteId == id && x.CodigoError == "VISTA_PREVIA_PRIVADA"));
        }, administracion: true);
}
