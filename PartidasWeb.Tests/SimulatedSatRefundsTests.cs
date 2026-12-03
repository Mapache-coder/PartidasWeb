using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    private const string WorkerRefund = "operador-devolucion";
    private const string AdminRefund = "admin-devolucion";
    private const string CashRefund = "caja-devolucion";
    private const string OwnerRefund = "propietario-devolucion";
    private const string DemoDni = "99999991";

    [LocalDbFact]
    public Task RefundRequiresOwnershipDistinctStaffAndCompletesOnceUnderConcurrency() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            await AddPersonAsync(provider, "sin-concesion", PortalPolicies.Administrador, null);
            await AddPersonAsync(provider, "caja-solo-pagos", PortalPolicies.CajeroSat, PortalPolicies.CajaSatPago);
            var id = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            Assert.Equal("DATOS_INVALIDOS", (await RefundAsync(provider, r => r.EvaluarAsync(WorkerRefund, id, null,
                "Motivo ficticio", " ", Guid.NewGuid(), Guid.NewGuid(), Ct, MotivoDevolucionSat.ImposibilidadDefinitivaEmision))).Codigo);
            Assert.False((await ProposeRefundAsync(provider, "otro", id)).Exito);
            var evaluation = await ProposeRefundAsync(provider, WorkerRefund, id);
            Assert.True(evaluation.Exito, evaluation.Codigo);
            var @case = await RefundCaseAsync(provider, id);
            Assert.False((await ManageRefundAsync(provider, @case, "Autorizar", actor: "sin-concesion")).Exito);
            Assert.False((await ManageRefundAsync(provider, @case, "Autorizar", actor: CashRefund)).Exito);
            Assert.True((await ManageRefundAsync(provider, @case, "Denegar")).Exito);
            @case = await RefundCaseAsync(provider, id);
            Assert.False((await ManageRefundAsync(provider, @case, "Reevaluar", "referencia privada inicial")).Exito);
            Assert.True((await ManageRefundAsync(provider, @case, "Reevaluar", "referencia privada nueva")).Exito);
            @case = await RefundCaseAsync(provider, id);
            var approval = Guid.NewGuid();
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar", key: approval)).Exito);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar", key: approval)).Exito);
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            Assert.Empty(await RefundAsync(provider, r => r.PropiasAsync("ajeno", id, Ct)));
            Assert.Null(await RefundAsync(provider, r => r.OrdenPropiaAsync("ajeno", @case.Id, Ct)));
            var order = await OwnerRefundOrderAsync(provider, @case.Id);
            Assert.Equal(13.40m, order.Caso.Importe);
            Assert.Equal(clock.GetUtcNow().AddDays(7), order.VenceUtc);
            Assert.Equal(order, await OwnerRefundOrderAsync(provider, @case.Id));
            Assert.Contains("<svg", Codigo128Sat.Renderizar(order.Referencia));
            Assert.False((await ExecuteRefundAsync(provider, order, Guid.NewGuid(), actor: "caja-solo-pagos")).Exito);
            Assert.Equal("SEPARACION_REQUERIDA", (await ExecuteRefundAsync(provider, order, Guid.NewGuid(), actor: AdminRefund)).Codigo);
            Assert.Equal("BENEFICIARIO_NO_COINCIDE", (await ExecuteRefundAsync(provider, order, Guid.NewGuid(), dni: "99999992")).Codigo);
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            var race = await Task.WhenAll(ExecuteRefundAsync(provider, order, first), ExecuteRefundAsync(provider, order, second));
            Assert.Single(race, x => x.Exito);
            Assert.Equal("COMPLETADA", (await ExecuteRefundAsync(provider, order, race[0].Exito ? first : second)).Codigo);
            Assert.Equal(EstadoExpediente.Devuelta, (await ReadAsync(provider, id)).Expediente.Estado);
            Assert.Equal(clock.GetUtcNow().AddHours(48), (await ReadAsync(provider, id)).PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Single(await db.DevolucionesSatV2.ToListAsync());
            FormattableString sql = $"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE ExpedienteId = {id} AND Tipo = 'DevolucionCompletada'";
            Assert.Equal(1, await db.Database.SqlQuery<int>(sql).SingleAsync());
            var history = await db.AuditoriaLogs.Where(x => x.ExpedienteId == id && x.Operacion == "M04.Devolucion").ToListAsync();
            Assert.Contains(history, x => x.CodigoError == "Denegar");
            Assert.Contains(history, x => x.CodigoError == "Reevaluar");
            Assert.Single(history, x => x.CodigoError == "COMPLETADA");
            Assert.All(history, x => Assert.NotEqual(Guid.Empty, x.CorrelationId));
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundExpiryReissueAndSqlFailurePreserveEntitlementAndSlot() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var id = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            Assert.True((await ProposeRefundAsync(provider, WorkerRefund, id)).Exito);
            var @case = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar")).Exito);
            var old = await OwnerRefundOrderAsync(provider, @case.Id);
            clock.Advance(TimeSpan.FromDays(7));
            Assert.Equal(old.Referencia, (await OwnerRefundOrderAsync(provider, @case.Id)).Referencia);
            Assert.False((await ExecuteRefundAsync(provider, old, Guid.NewGuid())).Exito);
            Assert.Equal(EstadoDevolucionSat.Autorizada, (await RefundCaseAsync(provider, id)).Estado);
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            @case = await RefundCaseAsync(provider, id);
            var reissue = Guid.NewGuid();
            Assert.True((await ManageRefundAsync(provider, @case, "Reemitir", key: reissue)).Exito);
            Assert.True((await ManageRefundAsync(provider, @case, "Reemitir", key: reissue)).Exito);
            var current = await OwnerRefundOrderAsync(provider, @case.Id);
            Assert.NotEqual(old.Referencia, current.Referencia);
            Assert.False((await ExecuteRefundAsync(provider, old, Guid.NewGuid())).Exito);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.DevolucionesSatV2 ADD CONSTRAINT CK_Test_RefundCompletion CHECK (Estado <> 'Completada')");
            var key = Guid.NewGuid();
            await Assert.ThrowsAsync<DbUpdateException>(() => ExecuteRefundAsync(provider, current, key));
            @case = await RefundCaseAsync(provider, id);
            Assert.Equal(EstadoDevolucionSat.EnEjecucion, @case.Estado);
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            Assert.False((await ManageRefundAsync(provider, @case, "Reemitir")).Exito);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.DevolucionesSatV2 DROP CONSTRAINT CK_Test_RefundCompletion");
            Assert.True((await ExecuteRefundAsync(provider, current, key)).Exito);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
            Assert.Single(await db.AuditoriaLogs.Where(x => x.ExpedienteId == id && x.CodigoError == "Reemitir").ToListAsync());
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundOfAuthenticatedLateChargeDoesNotReopenClosedRequestOrRecreateSlot() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var order = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.True((await OperarAsync(provider, Operacion(order, AccionSatV2.Vencer))).Exito);
            clock.Advance(TimeSpan.FromSeconds(1));
            var late = new SimulatedReceipt(order.Referencia, id, Guid.NewGuid(), 13.40m, "PEN", clock.GetUtcNow());
            Assert.False((await ReceiveAsync(provider, Seal(provider, late, "otro-emisor"))).Exito);
            Assert.False((await ProposeRefundAsync(provider, AdminRefund, id, late.Transaccion)).Exito);
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, Seal(provider, late))).Codigo);
            Assert.False((await ProposeRefundAsync(provider, WorkerRefund, id, late.Transaccion)).Exito);
            Assert.True((await ProposeRefundAsync(provider, AdminRefund, id, late.Transaccion)).Exito);
            var @case = await RefundCaseAsync(provider, id);
            Assert.True(@case.Excepcional);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar")).Exito);
            Assert.True((await ExecuteRefundAsync(provider, await OwnerRefundOrderAsync(provider, @case.Id), Guid.NewGuid())).Exito);
            var closed = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.CerradaSinPago, closed.Expediente.Estado);
            Assert.Null(closed.PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundOfReconciledUncertainSatChargeReleasesRetainedSlotWithoutStartingDeadline() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var order = await PayForAttentionAsync(provider, OwnerRefund, acts[0], AccionSatV2.SimularCobroIncierto);
            var id = order.ExpedienteId;
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await OperarAsync(provider, Operacion(order, AccionSatV2.Conciliar))).Codigo);
            var late = Assert.Single(await RefundAsync(provider, r => r.TardiosAsync(AdminRefund, Ct)));
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            await PersistirEvaluacionExcepcionalHistoricaAsync(provider, id, late.Cobro);
            var @case = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar")).Exito);
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            Assert.True((await ExecuteRefundAsync(provider, await OwnerRefundOrderAsync(provider, @case.Id), Guid.NewGuid())).Exito);
            var result = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.Devuelta, result.Expediente.Estado);
            Assert.Null(result.PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundOfSeparateHistoricalChargePreservesPublishedDocumentAndOriginalPayment() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            const string signer = "firmante-devolucion";
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var historical = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.True((await OperarAsync(provider, Operacion(historical, AccionSatV2.Anular))).Exito);
            var current = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.True((await OperarAsync(provider, Operacion(current, AccionSatV2.Cobrar))).Exito);
            var original = await ReadEmissionAsync(provider, id);
            Assert.True((await SignAsync(provider, signer, Command(original))).Exito);
            var published = await ReadEmissionAsync(provider, id);
            var before = await ReadAsync(provider, id);
            clock.Advance(TimeSpan.FromSeconds(1));
            var evidence = new SimulatedReceipt(historical.Referencia, id, Guid.NewGuid(), 13.40m, "PEN", clock.GetUtcNow());
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, Seal(provider, evidence))).Codigo);
            Assert.True((await ProposeRefundAsync(provider, AdminRefund, id, evidence.Transaccion)).Exito);
            var @case = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar")).Exito);
            Assert.True((await ExecuteRefundAsync(provider, await OwnerRefundOrderAsync(provider, @case.Id), Guid.NewGuid())).Exito);
            var after = await ReadAsync(provider, id);
            var unchanged = await ReadEmissionAsync(provider, id);
            Assert.Equal(EstadoExpediente.Entregado, after.Expediente.Estado);
            Assert.Equal((before.OrdenId, before.PagoConfirmadoUtc, before.PlazoHastaUtc), (after.OrdenId, after.PagoConfirmadoUtc, after.PlazoHastaUtc));
            Assert.Equal((published.ArchivoRef, published.HashFinal, published.Revision), (unchanged.ArchivoRef, unchanged.HashFinal, unchanged.Revision));
            Assert.True(await UseCertAsync(provider, x => x.VerificarPublicaAsync(published.CodigoPublico, Ct)));
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundOfHistoricalChargeRetainsSlotOfDifferentOrdinaryPaymentInProgress() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var historical = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.True((await OperarAsync(provider, Operacion(historical, AccionSatV2.Anular))).Exito);
            var current = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.True((await OperarAsync(provider, Operacion(current, AccionSatV2.Cobrar))).Exito);
            var before = await ReadAsync(provider, id);
            var evidence = new SimulatedReceipt(historical.Referencia, id, Guid.NewGuid(), 13.40m, "PEN", clock.GetUtcNow());
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, Seal(provider, evidence))).Codigo);
            Assert.True((await ProposeRefundAsync(provider, AdminRefund, id, evidence.Transaccion,
                motivo: MotivoDevolucionSat.CobroDuplicadoAcreditado)).Exito);
            var @case = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar")).Exito);
            Assert.True((await ExecuteRefundAsync(provider, await OwnerRefundOrderAsync(provider, @case.Id), Guid.NewGuid())).Exito);
            var after = await ReadAsync(provider, id);
            Assert.False(after.ConciliacionExcepcional);
            Assert.Equal((before.Expediente.Estado, before.OrdenId, before.PlazoHastaUtc),
                (after.Expediente.Estado, after.OrdenId, after.PlazoHastaUtc));
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundAndCertificationCannotBothWinTheSamePaidRequest() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            const string signer = "firmante-devolucion";
            await AddPersonAsync(provider, signer, PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada);
            var id = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            await AddOriginalAsync(provider, acts[0], OriginalDecision.VerificarApto);
            var work = Assert.Single(await UseAttentionAsync(provider, x => x.BandejaAsync(WorkerRefund, Ct)));
            Assert.Equal(OriginalResult.Success, await UseAttentionAsync(provider, x =>
                x.PrepararExistenteAsync(WorkerRefund, id, work.Revision, Guid.NewGuid(), Ct)));
            await UseCertAsync(provider, async x => { await x.AsignarPendientesAsync(Guid.NewGuid(), Ct); return true; });
            var row = await ReadEmissionAsync(provider, id);
            var refund = ProposeRefundAsync(provider, WorkerRefund, id);
            var sign = SignAsync(provider, signer, Command(row));
            await Task.WhenAll(refund, sign);
            Assert.NotEqual(refund.Result.Exito, sign.Result.Exito);
            if (sign.Result.Exito)
            {
                Assert.Equal(EstadoExpediente.Entregado, (await ReadAsync(provider, id)).Expediente.Estado);
                Assert.False((await ProposeRefundAsync(provider, WorkerRefund, id)).Exito);
                Assert.True(await UseCertAsync(provider, x => x.VerificarPublicaAsync(row.CodigoPublico, Ct)));
            }
            else
            {
                Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
                Assert.Equal(EstadoExpediente.NoEmitible, (await ReadAsync(provider, id)).Expediente.Estado);
                Assert.False(await UseCertAsync(provider, x => x.VerificarPublicaAsync(row.CodigoPublico, Ct)));
            }
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundOfMultipleLateChargesCanStartWithHistoricalCharge() => RefundMultipleLateChargesAsync(historicoPrimero: true);

    [LocalDbFact]
    public Task RefundOfMultipleLateChargesCanStartWithCurrentCharge() => RefundMultipleLateChargesAsync(historicoPrimero: false);

    private static Task RefundMultipleLateChargesAsync(bool historicoPrimero) =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var previous = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.True((await OperarAsync(provider, Operacion(previous, AccionSatV2.Anular))).Exito);
            var current = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.Equal("PAGO_INCIERTO", (await OperarAsync(provider, Operacion(current, AccionSatV2.SimularCobroIncierto))).Codigo);
            var historical = new SimulatedReceipt(previous.Referencia, id, Guid.NewGuid(), 13.40m, "PEN", clock.GetUtcNow());
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, Seal(provider, historical))).Codigo);
            clock.Advance(TimeSpan.FromMinutes(15));
            await PersistirEvaluacionExcepcionalHistoricaAsync(provider, id, historical.Transaccion);
            var pending = await RefundCaseAsync(provider, id);
            Assert.False((await ManageRefundAsync(provider, pending, "Autorizar")).Exito);
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await OperarAsync(provider, Operacion(current, AccionSatV2.Conciliar))).Codigo);
            var currentFact = Assert.Single(await RefundAsync(provider, r => r.TardiosAsync(AdminRefund, Ct)));
            var evaluation = await ProposeRefundAsync(provider, AdminRefund, id, currentFact.Cobro,
                motivo: MotivoDevolucionSat.CobroDuplicadoAcreditado);
            Assert.True(evaluation.Exito, evaluation.Codigo);
            var cases = await RefundAsync(provider, r => r.PropiasAsync(OwnerRefund, id, Ct));
            var currentCase = Assert.Single(cases, x => x.Id == evaluation.Id);
            var ordered = historicoPrimero ? new[] { pending, currentCase } : new[] { currentCase, pending };
            foreach (var item in ordered)
            {
                var approved = await ManageRefundAsync(provider, item, "Autorizar");
                Assert.True(approved.Exito, approved.Codigo);
                var refundOrder = await OwnerRefundOrderAsync(provider, item.Id);
                var key = Guid.NewGuid();
                Assert.True((await ExecuteRefundAsync(provider, refundOrder, key)).Exito);
                Assert.True((await ExecuteRefundAsync(provider, refundOrder, key)).Exito);
                Assert.False((await ExecuteRefundAsync(provider, refundOrder, Guid.NewGuid())).Exito);
                if (item == ordered[0])
                {
                    Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
                    Assert.Equal(EstadoExpediente.PendientePago, (await ReadAsync(provider, id)).Expediente.Estado);
                }
            }
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
            var result = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.Devuelta, result.Expediente.Estado);
            Assert.Null(result.PlazoHastaUtc);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Single(await db.CobrosSatV2.Where(x => x.ExpedienteId == id).ToListAsync());
            Assert.Equal(2, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE ExpedienteId = {id} AND Tipo = 'DevolucionCompletada'").SingleAsync());
            Assert.Equal(2, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE ExpedienteId = {id} AND Tipo = 'PagoConfirmado'").SingleAsync());
            var refunded = await db.DevolucionesSatV2.Where(x => x.ExpedienteId == id && x.Estado == EstadoDevolucionSat.Completada)
                .Select(x => x.CobroRef).ToListAsync();
            Assert.Equal(new[] { currentFact.Cobro, historical.Transaccion }.Order(), refunded.Order());
        }, devoluciones: true);

    [LocalDbFact]
    public Task RefundRecoveryKeepsOriginalKeyAfterCashierRevocationAndConcurrentTakeover() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            const string relief = "cajero-relevo";
            const string other = "cajero-relevo-segundo";
            await AddPersonAsync(provider, relief, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat);
            await AddPersonAsync(provider, other, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat);
            var id = (await PayForAttentionAsync(provider, OwnerRefund, acts[0])).ExpedienteId;
            Assert.True((await ProposeRefundAsync(provider, WorkerRefund, id)).Exito);
            var @case = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, @case, "Autorizar")).Exito);
            var order = await OwnerRefundOrderAsync(provider, @case.Id);
            var key = Guid.NewGuid();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.DevolucionesSatV2 ADD CONSTRAINT CK_Test_RefundRecovery CHECK (Estado <> 'Completada')");
            await Assert.ThrowsAsync<DbUpdateException>(() => ExecuteRefundAsync(provider, order, key));
            var grant = await identity.UserClaims.SingleAsync(x => x.UserId == CashRefund && x.ClaimValue == PortalPolicies.EjecutarDevolucionSat);
            identity.UserClaims.Remove(grant);
            await identity.SaveChangesAsync();
            Assert.False((await ExecuteRefundAsync(provider, order, key)).Exito);
            Assert.Equal("SEPARACION_REQUERIDA", (await ExecuteRefundAsync(provider, order, key, actor: AdminRefund)).Codigo);
            Assert.False((await ExecuteRefundAsync(provider, order, Guid.NewGuid(), actor: relief)).Exito);
            Assert.Null(await RefundAsync(provider, r => r.CajaAsync(CashRefund, order.Referencia, Ct)));
            Assert.Equal(key, (await RefundAsync(provider, r => r.CajaAsync(relief, order.Referencia, Ct)))?.ClaveEjecucion);
            Assert.False((await ManageRefundAsync(provider, await RefundCaseAsync(provider, id), "Reemitir")).Exito);
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.DevolucionesSatV2 DROP CONSTRAINT CK_Test_RefundRecovery");
            var race = await Task.WhenAll(ExecuteRefundAsync(provider, order, key, actor: relief), ExecuteRefundAsync(provider, order, key, actor: other));
            Assert.All(race, result => Assert.Equal("COMPLETADA", result.Codigo));
            var end = await db.DevolucionesSatV2.AsNoTracking().SingleAsync(x => x.Id == @case.Id);
            Assert.Contains(end.EjecutorId, new[] { relief, other });
            Assert.Equal(key, end.ClaveEjecucion);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
            Assert.Equal(CashRefund, await db.Database.SqlQuery<string>($"SELECT ActorId AS [Value] FROM dbo.EventosDevolucionSat WHERE DevolucionId = {@case.Id} AND Operacion = 'RESERVADA'").SingleAsync());
            Assert.Equal(end.EjecutorId, await db.Database.SqlQuery<string>($"SELECT ActorId AS [Value] FROM dbo.EventosDevolucionSat WHERE DevolucionId = {@case.Id} AND Operacion = 'COMPLETADA'").SingleAsync());
            Assert.Equal(1, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE ExpedienteId = {id} AND Tipo = 'DevolucionCompletada'").SingleAsync());
        }, devoluciones: true);

    private static async Task AddRefundPeopleAsync(ServiceProvider provider)
    {
        await AddPersonAsync(provider, WorkerRefund, PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente);
        await AddPersonAsync(provider, AdminRefund, PortalPolicies.Administrador, PortalPolicies.AutorizarDevolucionSat);
        await AddPersonAsync(provider, CashRefund, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat);
        await using var scope = provider.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        identity.Users.Add(new ApplicationUser { Id = OwnerRefund, Dni = DemoDni, UserName = DemoDni });
        identity.UserRoles.Add(new IdentityUserRole<string> { UserId = AdminRefund, RoleId = PortalPolicies.CajeroSat });
        identity.UserClaims.Add(new IdentityUserClaim<string> { UserId = AdminRefund, ClaimType = PortalPolicies.TipoPermiso, ClaimValue = PortalPolicies.EjecutarDevolucionSat });
        identity.UserClaims.Add(new IdentityUserClaim<string> { UserId = AdminRefund, ClaimType = PortalPolicies.TipoPermiso,
            ClaimValue = PortalPolicies.ResolverImposibilidadEmision });
        await identity.SaveChangesAsync();
        Assert.True(await UseAttentionAsync(provider, x => x.CambiarDisponibilidadAsync(WorkerRefund, true, Ct)));
    }

    private static async Task<T> RefundAsync<T>(ServiceProvider provider, Func<DevolucionesSat, Task<T>> op)
    {
        await using var scope = provider.CreateAsyncScope();
        return await op(scope.ServiceProvider.GetRequiredService<DevolucionesSat>());
    }

    private static async Task<CasoDevolucion> RefundCaseAsync(ServiceProvider provider, Guid id) =>
        Assert.Single(await RefundAsync(provider, r => r.PropiasAsync(OwnerRefund, id, Ct)));

    private static async Task<OrdenDevolucion> OwnerRefundOrderAsync(ServiceProvider provider, Guid id) =>
        Assert.IsType<OrdenDevolucion>(await RefundAsync(provider, r => r.OrdenPropiaAsync(OwnerRefund, id, Ct)));

    private static async Task<ResultadoDevolucion> ProposeRefundAsync(ServiceProvider provider, string actor, Guid id, Guid? late = null,
        bool historica = true, MotivoDevolucionSat? motivo = null)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var revision = late is null ? await db.AtencionesPagadas.Where(x => x.ExpedienteId == id)
            .Select(x => (Guid?)x.Revision).SingleOrDefaultAsync(Ct) : null;
        ResultadoDevolucion evaluacion;
        if (late is null && revision is { } revisionActual)
        {
            var imposibilidad = scope.ServiceProvider.GetRequiredService<ImposibilidadEmision>();
            var propuesta = await imposibilidad.ProponerAsync(actor, id, revisionActual, MotivoDevolucionSat.ImposibilidadDefinitivaEmision,
                "referencia privada inicial", Guid.NewGuid(), Ct);
            if (propuesta != OriginalResult.Success) return new(propuesta.ToString());
            var propuestaId = await db.EvaluacionesImposibilidadEmision.Where(x => x.ExpedienteId == id &&
                x.Estado == EstadoImposibilidadEmision.Pendiente).Select(x => x.Id).SingleAsync(Ct);
            var decision = await imposibilidad.ResolverAsync(AdminRefund, propuestaId, true, "Decisión ficticia", Guid.NewGuid(), Ct);
            if (decision != OriginalResult.Success) return new(decision.ToString());
            var caso = await db.DevolucionesSatV2.Where(x => x.ExpedienteId == id && !x.Excepcional).Select(x => x.Id).SingleAsync(Ct);
            evaluacion = new("EVALUADA", caso, id);
        }
        else
            evaluacion = await RefundAsync(provider, r => r.EvaluarAsync(actor, id, late, "Imposibilidad ficticia", "referencia privada inicial",
                Guid.NewGuid(), Guid.NewGuid(), Ct, motivo ?? MotivoDevolucionSat.CobroTardioSolicitudCerrada));
        if (historica && evaluacion.Exito)
            await db.DevolucionesSatV2.Where(x => x.Id == evaluacion.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.MotivoControlado, (MotivoDevolucionSat?)null), Ct);
        return evaluacion;
    }

    private static async Task PersistirEvaluacionExcepcionalHistoricaAsync(ServiceProvider provider, Guid id, Guid cobro)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        var evidencia = await db.Database.SqlQuery<Guid>($"""
            SELECT OrdenId AS [Value] FROM dbo.HechosSolicitudes
            WHERE ExpedienteId = {id} AND Referencia = {cobro} AND Tipo = 'PagoConfirmado' AND Resultado = 'CONCILIACION_EXCEPCIONAL'
            """).SingleAsync(Ct);
        db.DevolucionesSatV2.Add(new()
        {
            ExpedienteId = id, OrdenId = evidencia, CobroRef = cobro, Excepcional = true, Importe = 13.40m, Moneda = "PEN",
            Motivo = "Evaluación histórica ficticia", Evidencia = "referencia histórica ficticia"
        });
        await db.SaveChangesAsync(Ct);
    }

    private static Task<ResultadoDevolucion> ManageRefundAsync(ServiceProvider provider, CasoDevolucion @case, string action, string? evidence = null,
        string actor = AdminRefund, Guid? key = null) =>
        RefundAsync(provider, r => r.GestionarAsync(actor, @case.Id, @case.Revision, action, "Decisión ficticia", evidence, key ?? Guid.NewGuid(), Guid.NewGuid(), Ct));

    private static Task<ResultadoDevolucion> ExecuteRefundAsync(ServiceProvider provider, OrdenDevolucion order, Guid key,
        string actor = CashRefund, string dni = DemoDni) =>
        RefundAsync(provider, r => r.EjecutarAsync(actor, order.Referencia, dni, key, Guid.NewGuid(), Ct));
}
