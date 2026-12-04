using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task ImprovedRequestsCancellationChecksOwnershipAndRetainsUncertainAndLateEvidence() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "solicitante-cancelacion";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var orden = (await EmitirAsync(provider, owner, id, Guid.NewGuid())).Orden!;
            var revision = (await ReadAsync(provider, id)).Revision;
            var clave = Guid.NewGuid();
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await CancelarAsync(provider, "otro-ciudadano", id, clave, revision)).Codigo);
            Assert.True((await CancelarAsync(provider, owner, id, clave, revision)).Exito);
            Assert.Equal("REINTENTO", (await CancelarAsync(provider, owner, id, clave, revision)).Codigo);
            Assert.Equal(EstadoExpediente.CerradaSinPago, (await ReadAsync(provider, id)).Expediente.Estado);
            Assert.Empty(await SlotsAsync(provider, owner));
            var evidencia = Seal(provider, new(orden.Referencia, id, Guid.NewGuid(), orden.Importe, orden.Moneda, clock.GetUtcNow()));
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, evidencia)).Codigo);
            var cerrada = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.CerradaSinPago, cerrada.Expediente.Estado);
            Assert.Null(cerrada.PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, owner));

            var incierta = await PayForAttentionAsync(provider, owner, acts[1], AccionSatV2.SimularSinCobroIncierto);
            var estado = await ReadAsync(provider, incierta.ExpedienteId);
            Assert.Equal("PAGO_NO_DESCARTADO", (await CancelarAsync(provider, owner, incierta.ExpedienteId, Guid.NewGuid(), estado.Revision)).Codigo);
            Assert.Contains(incierta.ExpedienteId, await SlotsAsync(provider, owner));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Equal(1, await db.AuditoriaLogs.CountAsync(x => x.ExpedienteId == id && x.Operacion == "M04.CancelacionCiudadana"));
            Assert.False(await db.DevolucionesSatV2.AnyAsync(x => x.ExpedienteId == id || x.ExpedienteId == incierta.ExpedienteId));
        }, administracion: true);

    [LocalDbFact]
    public Task ImprovedRequestsCancellationSerializesCashierAndExpiry() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "carrera-cancelacion";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var orden = (await EmitirAsync(provider, owner, id, Guid.NewGuid())).Orden!;
            var revision = (await ReadAsync(provider, id)).Revision;
            var cancelacion = CancelarAsync(provider, owner, id, Guid.NewGuid(), revision);
            var pago = OperarAsync(provider, Operacion(orden, AccionSatV2.Cobrar));
            await Task.WhenAll(cancelacion, pago);
            Assert.NotEqual((await cancelacion).Exito, (await pago).Exito);
            var resultado = await ReadAsync(provider, id);
            if ((await pago).Exito)
            {
                Assert.NotNull(resultado.PlazoHastaUtc);
                Assert.Contains(id, await SlotsAsync(provider, owner));
                Assert.Equal("PAGO_NO_DESCARTADO", (await CancelarAsync(provider, owner, id, Guid.NewGuid(), resultado.Revision)).Codigo);
            }
            else
            {
                Assert.Equal(EstadoExpediente.CerradaSinPago, resultado.Expediente.Estado);
                Assert.DoesNotContain(id, await SlotsAsync(provider, owner));
            }

            var idVence = (await CreateAsync(provider, owner, acts[1])).ExpedienteId!.Value;
            var ordenVence = (await EmitirAsync(provider, owner, idVence, Guid.NewGuid())).Orden!;
            var revisionVence = (await ReadAsync(provider, idVence)).Revision;
            clock.Advance(TimeSpan.FromMinutes(15));
            var cerrar = OperarAsync(provider, Operacion(ordenVence, AccionSatV2.Vencer));
            var cancelar = CancelarAsync(provider, owner, idVence, Guid.NewGuid(), revisionVence);
            await Task.WhenAll(cerrar, cancelar);
            Assert.NotEqual((await cerrar).Exito, (await cancelar).Exito);
            Assert.Equal(EstadoExpediente.CerradaSinPago, (await ReadAsync(provider, idVence)).Expediente.Estado);
            Assert.DoesNotContain(idVence, await SlotsAsync(provider, owner));
        }, administracion: true);

    [LocalDbFact]
    public Task ImprovedRequestsHistoryUsesExactCutoffsAndKeepsLegacyAndFinancialObligationsVisible() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "ciudadano-historia";
            const string signer = "firmante-historia";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var orden = (await EmitirAsync(provider, owner, id, Guid.NewGuid())).Orden!;
            Assert.True((await CancelarAsync(provider, owner, id, Guid.NewGuid(), (await ReadAsync(provider, id)).Revision)).Exito);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddOriginalAsync(provider, acts[1], OriginalDecision.VerificarApto);
            var publicada = (await PayForAttentionAsync(provider, owner, acts[1])).ExpedienteId;
            Assert.True((await SignAsync(provider, signer, Command(await ReadEmissionAsync(provider, publicada)))).Exito);
            var retenida = await PayForAttentionAsync(provider, owner, acts[2], AccionSatV2.SimularSinCobroIncierto);

            await using var scope = provider.CreateAsyncScope();
            var servicio = scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
            var workflows = scope.ServiceProvider.GetRequiredService<MvcWorkflowServices>();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            db.Expedientes.Add(new Expediente
            {
                CiudadanoId = "89990001", NumeroExpediente = "LEGADO-SIN-FECHA-CIERRE", Estado = EstadoExpediente.CerradaSinPago,
                FechaCreacionUtc = clock.GetUtcNow().AddYears(-1), FechaActualizacionUtc = clock.GetUtcNow().AddYears(-1)
            });
            db.Expedientes.Add(new Expediente
            {
                CiudadanoId = "89990001", NumeroExpediente = "LEGADO-ENTREGADO", Estado = EstadoExpediente.Entregado,
                FechaCreacionUtc = clock.GetUtcNow().AddYears(-1), FechaActualizacionUtc = clock.GetUtcNow().AddYears(-1)
            });
            await db.SaveChangesAsync();
            var viejo = Assert.Single(await workflows.GetCitizenExpedientesAsync("89990001", null, Ct),
                x => x.Estado == EstadoExpediente.CerradaSinPago);
            var inicio = clock.GetUtcNow();
            var propias = await servicio.ConsultarAsync(owner, null, Ct);
            var cerrada = Assert.Single(propias, x => x.ExpedienteId == id);
            var entrega = Assert.Single(propias, x => x.ExpedienteId == publicada);
            Assert.Equal(FiltroSeguimiento.Recientes, cerrada.Grupo(inicio.AddHours(24).AddSeconds(-1)));
            Assert.Equal(FiltroSeguimiento.Archivadas, cerrada.Grupo(inicio.AddHours(24)));
            Assert.Equal(FiltroSeguimiento.Recientes, entrega.Grupo(inicio.AddDays(90).AddSeconds(-1)));
            Assert.Equal(FiltroSeguimiento.Archivadas, entrega.Grupo(inicio.AddDays(90)));
            Assert.True(entrega.Coincide(FiltroSeguimiento.Entregadas, inicio.AddDays(90)));
            Assert.True(cerrada.Coincide(FiltroSeguimiento.Finalizadas, inicio.AddHours(24)));
            Assert.False(entrega.MostrarPlazoEmision);
            var historial = await servicio.HistorialAsync(owner, publicada, Ct);
            Assert.Contains(historial, x => x.Tipo == TipoHechoSolicitud.Publicacion && x.Titulo == "Documento disponible");
            Assert.Equal(FiltroSeguimiento.Recientes, viejo.Grupo(inicio.AddYears(1)));
            Assert.Equal(FiltroSeguimiento.Activas, Assert.Single(propias, x => x.ExpedienteId == retenida.ExpedienteId).Grupo(inicio.AddYears(1)));
            Assert.Equal(inicio.AddHours(48), entrega.PlazoHastaUtc);
            Assert.Equal(inicio.AddMinutes(15), Assert.Single(propias, x => x.ExpedienteId == retenida.ExpedienteId).ReservaHastaUtc);
            Assert.Equal(TimeSpan.FromHours(-5), HorarioPeruano.Local(inicio).Offset);
            Assert.Equal(2, await servicio.CuposDisponiblesAsync(owner, Ct));
            Assert.Empty(await servicio.ConsultarAsync("otro-ciudadano", id, Ct));
            clock.Advance(TimeSpan.FromDays(90));
            await using var pdf = await UseCertAsync(provider, x => x.DescargarAsync(owner, publicada, Ct));
            Assert.NotNull(pdf);
            Assert.Null(await UseCertAsync(provider, x => x.DescargarAsync("otro-ciudadano", publicada, Ct)));
            var evidencia = Seal(provider, new(orden.Referencia, id, Guid.NewGuid(), orden.Importe, orden.Moneda, inicio));
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, evidencia)).Codigo);
            var pendiente = Assert.Single(await servicio.ConsultarAsync(owner, id, Ct));
            Assert.Equal(FiltroSeguimiento.Activas, pendiente.Grupo(clock.GetUtcNow()));
            Assert.False(pendiente.Coincide(FiltroSeguimiento.Finalizadas, clock.GetUtcNow()));
            var inicioCiudadano = await servicio.InicioAsync(owner, Ct);
            Assert.Equal(2, inicioCiudadano.CuposDisponibles);
            Assert.Equal(2, inicioCiudadano.TramitesActivos);
            Assert.Equal(1, inicioCiudadano.PartidasEntregadas);
            Assert.Equal(3, inicioCiudadano.SolicitudesRecientes.Count);
            Assert.Equal(id, inicioCiudadano.SolicitudesRecientes[0].ExpedienteId);
            var conHistorial = await servicio.InicioAsync(owner, Ct, "89990001");
            Assert.Equal(2, conHistorial.CuposDisponibles);
            Assert.Equal(2, conHistorial.TramitesActivos);
            Assert.Equal(2, conHistorial.PartidasEntregadas);
            Assert.Equal(inicioCiudadano.SolicitudesRecientes, conHistorial.SolicitudesRecientes);
        }, administracion: true);

    [LocalDbFact]
    public Task ImprovedRequestsQueueNotifiesEligibleSupervisorOnceAndKeepsDeadline() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string supervisor = "supervisor-cola";
            const string worker = "trabajador-cola";
            var id = (await PayForAttentionAsync(provider, "solicitante-en-cola", acts[0])).ExpedienteId;
            Assert.Equal(EstadoExpediente.ColaTrabajador, (await ReadAsync(provider, id)).Expediente.Estado);
            await AddPersonAsync(provider, supervisor, PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos);
            await AddPersonAsync(provider, "administrador-sin-supervision", PortalPolicies.Administrador, null);
            await Task.WhenAll(UseAttentionAsync(provider, x => x.DespacharAsync(Guid.NewGuid(), Ct)),
                UseAttentionAsync(provider, x => x.DespacharAsync(Guid.NewGuid(), Ct)));
            await using var scope = provider.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AvisosOperativos>();
            var aviso = Assert.Single(await service.BandejaAsync(supervisor, null, Ct, institucional: true));
            Assert.Equal(TipoAvisoTramite.ColaSinTrabajador, aviso.Tipo);
            Assert.Equal(id, aviso.ExpedienteId);
            Assert.Empty(await service.BandejaAsync("administrador-sin-supervision", null, Ct, institucional: true));
            var plazo = (await ReadAsync(provider, id)).PlazoHastaUtc;
            clock.Advance(TimeSpan.FromHours(3));
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct)));
            await UseAttentionAsync(provider, x => x.DespacharAsync(Guid.NewGuid(), Ct));
            Assert.Equal(id, Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct))).Id);
            Assert.Equal(plazo, (await ReadAsync(provider, id)).PlazoHastaUtc);
            Assert.Single(await service.BandejaAsync(supervisor, null, Ct, institucional: true));
        }, administracion: true);

    [LocalDbFact]
    public Task ImprovedRequestsCorrectionResolvesUnpublishedApprovalAndRequiresNewReviewedPdf() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string worker = "preparador-subsanacion";
            const string signer = "firmante-subsanacion";
            const string owner = "ciudadano-subsanacion";
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct));
            var id = (await PayForAttentionAsync(provider, owner, acts[0])).ExpedienteId;
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var asignada = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x =>
                x.PrepararExistenteAsync(worker, id, asignada.Revision, Guid.NewGuid(), Ct)));
            await DispatchCertificationAsync(provider);
            var previa = await ReadEmissionAsync(provider, id);
            var cmd = Command(previa);
            var plazo = (await ReadAsync(provider, id)).PlazoHastaUtc;

            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var originales = scope.ServiceProvider.GetRequiredService<RegistryOriginals>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas ADD CONSTRAINT CK_Test_Subsanacion CHECK ([Estado] <> 'Publicada')");
            await Assert.ThrowsAsync<DbUpdateException>(() => SignAsync(provider, signer, cmd));
            var previo = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.ArchivoVerificado, previo.Estado);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.EmisionesSimuladas DROP CONSTRAINT CK_Test_Subsanacion");

            await using var pdf = new MemoryStream(RegistryUniquenessSqlTests.DemoPdf("PDF SUBSANADO - FICTICIO"));
            Assert.Equal(OriginalResult.Success, await originales.UploadAsync(acts[0], pdf, "Prueba", worker, Ct));
            var candidato = Assert.Single(await originales.ListAsync(acts[0], Ct), x => x.Estado == EstadoOriginal.Cargado);
            Assert.Equal(OriginalResult.Conflict, await originales.ReviewAsync(acts[0], candidato.Id, candidato.Revision,
                OriginalDecision.VerificarApto, null, worker, Ct));
            var lista = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct, preparadas: true)));
            Assert.Equal(OriginalResult.Missing, await UseAttentionAsync(provider, x =>
                x.SubsanarAsync("otro-trabajador", id, lista.Revision, "Incidencia", Guid.NewGuid(), Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x =>
                x.SubsanarAsync(worker, id, lista.Revision, "Corregir el PDF preparado", Guid.NewGuid(), Ct)));
            var observada = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct)));
            Assert.Equal(EstadoExpediente.Subsanacion, observada.EstadoTramite);
            Assert.Equal(OriginalResult.Conflict, await UseAttentionAsync(provider, x =>
                x.PrepararExistenteAsync(worker, id, observada.Revision, Guid.NewGuid(), Ct)));
            Assert.False((await SignAsync(provider, signer, cmd)).Exito);
            var invalida = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoEmisionSimulada.Invalidada, invalida.Estado);
            Assert.Equal(previo.ArchivoRef, invalida.ArchivoRef);
            Assert.Equal(previo.ClaveAprobacion, invalida.ClaveAprobacion);
            Assert.Equal(plazo, (await ReadAsync(provider, id)).PlazoHastaUtc);
            Assert.Contains(id, await SlotsAsync(provider, owner));
            Assert.Equal(OriginalResult.Invalid, await UseAttentionAsync(provider, x => x.RevisarAsync(worker, id, observada.Revision,
                new(candidato.Id, candidato.Revision, OriginalDecision.VerificarApto, null, true, false, true), Guid.NewGuid(), Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x => x.RevisarAsync(worker, id, observada.Revision,
                new(candidato.Id, candidato.Revision, OriginalDecision.VerificarApto, null, true, true, true), Guid.NewGuid(), Ct)));
            await DispatchCertificationAsync(provider);
            var nueva = await db.EmisionesSimuladas.AsNoTracking().SingleAsync(x => x.ExpedienteId == id && x.Id != previa.Id);
            Assert.Equal(candidato.Id, nueva.OriginalId);
            Assert.Null(nueva.ClaveAprobacion);
            Assert.True((await SignAsync(provider, signer, Command(nueva))).Exito);
            Assert.Equal(plazo, (await ReadAsync(provider, id)).PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, owner));
            Assert.Single(await db.EmisionesSimuladas.Where(x => x.ExpedienteId == id && x.Estado == EstadoEmisionSimulada.Publicada).ToListAsync());
            Assert.Equal(OriginalResult.Missing, await UseAttentionAsync(provider, x =>
                x.SubsanarAsync(worker, id, observada.Revision, "Otra observación", Guid.NewGuid(), Ct)));
        }, administracion: true);

    [LocalDbFact]
    public Task ImprovedRequestsCorrectionCanRevalidateUnchangedOriginalWithoutReusingApproval() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string worker = "preparador-ratificacion";
            const string supervisor = "supervisor-ratificacion";
            const string signer = "firmante-ratificacion";
            await AddPersonAsync(provider, worker, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
            await AddPersonAsync(provider, supervisor, PortalPolicies.Administrador, PortalPolicies.ReasignarExpediente);
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(worker, true, Ct));
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await PayForAttentionAsync(provider, "cuenta-ratificacion", acts[0])).ExpedienteId;
            var anterior = await ReadEmissionAsync(provider, id);
            var sinResponsable = Assert.Single(await UseAttentionAsync(provider, x => x.SupervisarAsync(Ct, incluirPreparadas: true)));
            Assert.Null(sinResponsable.Trabajador);
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x =>
                x.ReasignarAsync(supervisor, id, sinResponsable.Revision, worker, "Completar observación administrativa", Guid.NewGuid(), Ct)));
            var tarea = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(worker, Ct)));
            Assert.Equal(EstadoExpediente.Subsanacion, tarea.EstadoTramite);
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x => x.RevisarAsync(worker, id, tarea.Revision,
                new(anterior.OriginalId, anterior.RevisionOriginal, OriginalDecision.VerificarApto, null, true, true, true), Guid.NewGuid(), Ct)));
            await DispatchCertificationAsync(provider);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var nueva = await db.EmisionesSimuladas.AsNoTracking().SingleAsync(x => x.ExpedienteId == id && x.Id != anterior.Id);
            Assert.NotEqual(anterior.RevisionPreparacion, nueva.RevisionPreparacion);
            Assert.Equal(anterior.OriginalId, nueva.OriginalId);
            Assert.Null(nueva.ClaveAprobacion);
            Assert.False((await SignAsync(provider, signer, Command(anterior))).Exito);
            Assert.True((await SignAsync(provider, signer, Command(nueva))).Exito);
        }, administracion: true);

    private static async Task<ResultadoSolicitud> CancelarAsync(ServiceProvider provider, string owner, Guid id, Guid clave, Guid revision)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PagosSatV2>()
            .CancelarPropiaAsync(owner, id, clave, revision, Guid.NewGuid(), Ct);
    }
}
