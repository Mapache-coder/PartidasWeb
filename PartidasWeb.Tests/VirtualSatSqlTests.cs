using Microsoft.EntityFrameworkCore;
using System.Net;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using PdfSharp.Pdf.IO;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task VirtualSatHttpRejectsFinancialFieldsBeforeAnyEffectsWithValidAntiforgery() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await using var portal = new SecurityWorkflowTests.Portal { LocalDbConnection = db.Database.GetConnectionString(), Record = acts[0] };
            await portal.InitializeAsync();
            var id = await portal.CrearSolicitudVirtualAsync("80000001");
            using var browser = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
            var page = await browser.GetStringAsync($"/PagosSat/Orden/{id}");
            var recibida = await ReadAsync(provider, id);
            var campos = new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = SecurityWorkflowTests.Portal.Token(page),
                ["clave"] = SecurityWorkflowTests.Portal.Field(page, "clave")
            };
            var ruta = $"/PagosSat/Pagar/{id}";
            foreach (var (campo, valor) in new[] { ("importe", "0.01"), ("Moneda", "USD"), ("estado", "Pagada") })
            {
                campos[campo] = valor;
                using var rechazo = await SecurityWorkflowTests.Portal.PostAsync(browser, ruta, campos);
                Assert.Equal(HttpStatusCode.BadRequest, rechazo.StatusCode);
                Assert.Contains("solo admite", await rechazo.Content.ReadAsStringAsync());
                campos.Remove(campo);
            }
            using (var rechazo = await SecurityWorkflowTests.Portal.PostAsync(browser, $"{ruta}?estado=Pagada", campos))
            {
                Assert.Equal(HttpStatusCode.BadRequest, rechazo.StatusCode);
                Assert.Contains("solo admite", await rechazo.Content.ReadAsStringAsync());
            }
            var intacta = await ReadAsync(provider, id);
            Assert.Equal((recibida.Expediente.Estado, recibida.Revision, recibida.ReservaHastaUtc),
                (intacta.Expediente.Estado, intacta.Revision, intacta.ReservaHastaUtc));
            Assert.Null(intacta.PagoConfirmadoUtc);
            Assert.Null(intacta.PlazoHastaUtc);
            Assert.False(await db.OrdenesSatV2.AnyAsync(x => x.ExpedienteId == id));
            Assert.False(await db.CobrosSatV2.AnyAsync(x => x.ExpedienteId == id));
            Assert.False(await db.AtencionesPagadas.AnyAsync(x => x.ExpedienteId == id));
            Assert.Equal(id, Assert.Single(await SlotsAsync(provider, recibida.SolicitanteId)));
            using var legitimo = await SecurityWorkflowTests.Portal.PostAsync(browser, ruta, campos);
            Assert.Equal(HttpStatusCode.Redirect, legitimo.StatusCode);
            Assert.NotNull((await ReadAsync(provider, id)).PagoConfirmadoUtc);
            Assert.Equal(1, await db.CobrosSatV2.CountAsync(x => x.ExpedienteId == id));
        }, atencion: true);

    [LocalDbFact]
    public Task VirtualSatConfirmsOnePaymentAndBlocksLegacyAndForeignOperations() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "propietario-virtual";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var key = Guid.NewGuid();
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await VirtualPayAsync(provider, "ajeno", id, key)).Codigo);
            Assert.Equal("PAGO_VIRTUAL_REQUERIDO", (await WithSatAsync(provider,
                s => s.EmitirAsync(owner, id, key, Guid.NewGuid(), Ct))).Codigo);
            var race = await Task.WhenAll(VirtualPayAsync(provider, owner, id, key),
                VirtualPayAsync(provider, owner, id, key), VirtualPayAsync(provider, owner, id, Guid.NewGuid()));
            Assert.All(race, x => Assert.Equal("PAGO_CONFIRMADO", x.Codigo));
            var order = race[0].Orden!;
            Assert.All(race, x => Assert.Equal(order.Comprobante, x.Orden?.Comprobante));
            Assert.Null(await WithSatAsync(provider, s => s.ConsultarCajaAsync(order.Referencia, Ct)));
            Assert.Null(await WithSatAsync(provider, s => s.ConsultarPropiaAsync(owner, order.Referencia, Ct)));
            Assert.Equal("PAGO_VIRTUAL_REQUERIDO", (await OperarAsync(provider, Operacion(order, AccionSatV2.Cobrar))).Codigo);
            var row = await ReadAsync(provider, id);
            Assert.Equal(clock.GetUtcNow(), row.PagoConfirmadoUtc);
            Assert.Equal(clock.GetUtcNow().AddHours(48), row.PlazoHastaUtc);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Equal(1, await db.OrdenesSatV2.CountAsync(x => x.ExpedienteId == id));
            Assert.Equal(1, await db.CobrosSatV2.CountAsync(x => x.ExpedienteId == id));
            Assert.Equal(1, await db.AvisosTramite.CountAsync(x => x.ExpedienteId == id && x.Tipo == TipoAvisoTramite.PagoConfirmado));
            var constancias = new ConstanciasFinancieras(db);
            Assert.Null(await constancias.PagoAsync("ajeno", id, Ct));
            var datos = Assert.IsType<DatosConstanciaFinanciera>(await constancias.PagoAsync(owner, id, Ct));
            Assert.Equal(order.Comprobante, datos.Referencia);
            AssertPdfFinanciero(datos, "Pago confirmado");
        }, administracion: true);

    [LocalDbFact]
    public Task VirtualSatRecoveryPreservesEvidenceAndRoutesLatePaymentToReconciliation() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "propietario-reinicio";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var vencimiento = (await ReadAsync(provider, id)).ReservaHastaUtc;
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE dbo.OrdenesSatV2 ADD CONSTRAINT CK_PruebaVirtualConfirmacion CHECK ([Estado] <> 'Pagada')
                """);
            var key = Guid.NewGuid();
            await Assert.ThrowsAsync<DbUpdateException>(() => VirtualPayAsync(provider, owner, id, key));
            Assert.True((await ReadAsync(provider, id)).PagoIncierto);
            Assert.Contains(id, await SlotsAsync(provider, owner));
            var orden = await db.OrdenesSatV2.AsNoTracking().Include(x => x.Cobro).SingleAsync(x => x.ExpedienteId == id);
            Assert.NotNull(orden.Cobro);
            Assert.Null(await new ConstanciasFinancieras(db).PagoAsync(owner, id, Ct));
            Assert.False((await CancelarAsync(provider, owner, id, Guid.NewGuid(), (await ReadAsync(provider, id)).Revision)).Exito);
            clock.Advance(TimeSpan.FromMinutes(16));
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.OrdenesSatV2 DROP CONSTRAINT CK_PruebaVirtualConfirmacion");
            var result = await VirtualPayAsync(provider, owner, id, key);
            Assert.Equal("CONCILIACION_EXCEPCIONAL", result.Codigo);
            Assert.Equal(orden.Cobro!.Referencia, result.Orden!.Comprobante);
            var row = await ReadAsync(provider, id);
            Assert.Equal(vencimiento, row.ReservaHastaUtc);
            Assert.Null(row.PlazoHastaUtc);
            Assert.Contains(id, await SlotsAsync(provider, owner));
            Assert.Empty(await db.AvisosTramite.Where(x => x.ExpedienteId == id && x.Tipo == TipoAvisoTramite.PagoConfirmado).ToListAsync());
            var historial = await scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>().HistorialAsync(owner, id, Ct);
            var verificacion = Assert.Single(historial, hito => hito.Tipo == TipoHechoSolicitud.PagoIncierto);
            var conciliacion = Assert.Single(historial, hito => hito.Tipo == TipoHechoSolicitud.PagoConfirmado);
            Assert.Equal(verificacion.FechaUtc, conciliacion.FechaUtc);
            Assert.Equal(new[] { "Pago en verificación", "Pago en conciliación" },
                historial.Where(hito => hito.Tipo is TipoHechoSolicitud.PagoIncierto or TipoHechoSolicitud.PagoConfirmado)
                    .Select(hito => hito.Titulo));
        }, administracion: true);

    [LocalDbFact]
    public Task VirtualSatRetriesOnlyAfterDefinitiveAbsenceAndKeepsTheOriginalReservation() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            const string owner = "propietario-sin-cobro";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var key = Guid.NewGuid();
            var ordenPrevia = (await EmitirAsync(provider, owner, id, key)).Orden!;
            Assert.Equal("PAGO_INCIERTO",
                (await OperarAsync(provider, Operacion(ordenPrevia, AccionSatV2.SimularSinCobroIncierto))).Codigo);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            // Use the simulator's explicit no-debit evidence to represent an interrupted virtual attempt.
            await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.PagoVirtual, true));
            Assert.Equal("ORDEN_ANULADA", (await VirtualPayAsync(provider, owner, id, key)).Codigo);
            Assert.Equal("ORDEN_ANULADA", (await VirtualPayAsync(provider, owner, id, key)).Codigo);
            var confirmada = await VirtualPayAsync(provider, owner, id, Guid.NewGuid());
            Assert.Equal("PAGO_CONFIRMADO", confirmada.Codigo);
            Assert.Equal(ordenPrevia.VenceUtc, confirmada.Orden!.VenceUtc);
            Assert.NotEqual(ordenPrevia.Referencia, confirmada.Orden.Referencia);
            Assert.Equal(1, await db.CobrosSatV2.CountAsync(x => x.ExpedienteId == id));
        }, sat: true);

    [LocalDbFact]
    public Task VirtualSatCancellationExpiryAndSuspensionSerializeWithCharging() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "propietario-carrera";
            var id = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var revision = (await ReadAsync(provider, id)).Revision;
            var cancelar = CancelarAsync(provider, owner, id, Guid.NewGuid(), revision);
            var pagar = VirtualPayAsync(provider, owner, id, Guid.NewGuid());
            await Task.WhenAll(cancelar, pagar);
            Assert.NotEqual(cancelar.Result.Exito, pagar.Result.Codigo == "PAGO_CONFIRMADO");
            var suspendida = (await CreateAsync(provider, owner, acts[1])).ExpedienteId!.Value;
            var expirada = (await CreateAsync(provider, owner, acts[2])).ExpedienteId!.Value;
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.ActasRegistrales.Where(x => x.ActaRegistralId == acts[1]).ExecuteUpdateAsync(u => u.SetProperty(x => x.Suspendida, true));
            Assert.Equal("ACTA_SUSPENDIDA", (await VirtualPayAsync(provider, owner, suspendida, Guid.NewGuid())).Codigo);
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.False((await VirtualPayAsync(provider, owner, expirada, Guid.NewGuid())).Exito);
            Assert.False(await db.OrdenesSatV2.AnyAsync(x => x.ExpedienteId == expirada || x.ExpedienteId == suspendida));
        }, sat: true);

    [LocalDbFact]
    public Task VirtualSatRefundRecoversWithDifferentCashierAndLeavesIndicatorsAndReceiptsConsistent() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            const string relevo = "relevo-devolucion-virtual";
            await AddPersonAsync(provider, relevo, PortalPolicies.CajeroSat, PortalPolicies.EjecutarDevolucionSat);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            Assert.Equal("PAGO_CONFIRMADO", (await VirtualPayAsync(provider, OwnerRefund, id, Guid.NewGuid())).Codigo);
            var propuesta = await ProposeRefundAsync(provider, WorkerRefund, id, historica: false);
            Assert.True(propuesta.Exito, propuesta.Codigo);
            var caso = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, caso, "Autorizar")).Exito);
            Assert.Null(await RefundAsync(provider, s => s.OrdenPropiaAsync(OwnerRefund, caso.Id, Ct)));
            Assert.Empty(await RefundAsync(provider, s => s.BandejaVirtualAsync(AdminRefund, Ct)));
            var pendiente = Assert.Single(await RefundAsync(provider, s => s.BandejaVirtualAsync(CashRefund, Ct)));
            Task<ResultadoDevolucion> Ejecutar(string actor, Guid clave) =>
                RefundAsync(provider, s => s.EjecutarVirtualAsync(actor, caso.Id, clave, Guid.NewGuid(), Ct));
            Assert.Equal("SEPARACION_REQUERIDA", (await Ejecutar(AdminRefund, pendiente.Clave)).Codigo);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var constancias = new ConstanciasFinancieras(db);
            Assert.Null(await constancias.DevolucionAsync(OwnerRefund, caso.Id, Ct));
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE dbo.DevolucionesSatV2 ADD CONSTRAINT CK_PruebaDevolucionVirtual CHECK ([Estado] <> 'Completada')
                """);
            await Assert.ThrowsAsync<DbUpdateException>(() => Ejecutar(CashRefund, pendiente.Clave));
            Assert.Contains(id, await SlotsAsync(provider, OwnerRefund));
            var enCola = Assert.Single(await RefundAsync(provider, s => s.BandejaVirtualAsync(relevo, Ct)));
            Assert.Equal(pendiente.Clave, enCola.Clave);
            var identidad = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await identidad.UserClaims.Where(x => x.UserId == CashRefund && x.ClaimValue == PortalPolicies.EjecutarDevolucionSat)
                .ExecuteDeleteAsync(Ct);
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await Ejecutar(CashRefund, pendiente.Clave)).Codigo);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.DevolucionesSatV2 DROP CONSTRAINT CK_PruebaDevolucionVirtual");
            var race = await Task.WhenAll(Ejecutar(relevo, enCola.Clave), Ejecutar(relevo, enCola.Clave));
            Assert.All(race, x => Assert.Equal("COMPLETADA", x.Codigo));
            Assert.False((await Ejecutar(relevo, Guid.NewGuid())).Exito);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
            Assert.False(await db.CodigosDevolucionSat.AnyAsync(x => x.DevolucionId == caso.Id));
            Assert.Equal(1, await db.AvisosTramite.CountAsync(x => x.ExpedienteId == id && x.Tipo == TipoAvisoTramite.DevolucionCompletada));
            Assert.Null(await constancias.DevolucionAsync("ajeno", caso.Id, Ct));
            var datos = Assert.IsType<DatosConstanciaFinanciera>(await constancias.DevolucionAsync(OwnerRefund, caso.Id, Ct));
            AssertPdfFinanciero(datos, "Devolución completada");
            var admin = scope.ServiceProvider.GetRequiredService<ConsultasAdministrativas>();
            var cifras = await admin.IndicadoresAsync(FiltroAdmin.Crear(null, null, null, clock.GetUtcNow()), Ct);
            Assert.Equal((13.40m, 13.40m, 0m), (cifras.Bruta, cifras.Devuelta, cifras.Neta));
        }, administracion: true);

    [LocalDbFact]
    public Task VirtualSatMigrationPreservesPendingHistoricalOrdersAndCodes() =>
        WithDatabaseAsync(async (provider, _, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var pago = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var antigua = (await EmitirAsync(provider, OwnerRefund, pago, Guid.NewGuid())).Orden!;
            var pagada = (await PayForAttentionAsync(provider, OwnerRefund, acts[1])).ExpedienteId;
            Assert.True((await ProposeRefundAsync(provider, WorkerRefund, pagada)).Exito);
            var caso = await RefundCaseAsync(provider, pagada);
            Assert.True((await ManageRefundAsync(provider, caso, "Autorizar")).Exito);
            var original = await OwnerRefundOrderAsync(provider, caso.Id);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var identidad = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var history = (await identidad.Database.GetAppliedMigrationsAsync()).ToArray();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261203155923_CertificateDisplayIdentityV2");
            await migrator.MigrateAsync();
            Assert.Equal(history, await identidad.Database.GetAppliedMigrationsAsync());
            Assert.False((await ReadAsync(provider, pago)).PagoVirtual);
            Assert.Equal(antigua.Referencia, (await WithSatAsync(provider, s => s.ConsultarCajaAsync(antigua.Referencia, Ct)))!.Referencia);
            Assert.Equal("PAGO_CONFIRMADO", (await OperarAsync(provider, Operacion(antigua, AccionSatV2.Cobrar))).Codigo);
            Assert.Equal(original.Referencia, (await OwnerRefundOrderAsync(provider, caso.Id)).Referencia);
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await RefundAsync(provider,
                x => x.EjecutarVirtualAsync(CashRefund, caso.Id, Guid.NewGuid(), Guid.NewGuid(), Ct))).Codigo);
            Assert.True((await ExecuteRefundAsync(provider, original, Guid.NewGuid())).Exito);
        }, administracion: true);

    [LocalDbFact]
    public Task VirtualSatLateChargeOnClosedRequestCanBeRefundedWithoutReopening() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var clave = Guid.NewGuid();
            var orden = (await EmitirAsync(provider, OwnerRefund, id, clave)).Orden!;
            Assert.Equal("PAGO_INCIERTO",
                (await OperarAsync(provider, Operacion(orden, AccionSatV2.SimularSinCobroIncierto))).Codigo);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.PagoVirtual, true));
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.Equal("ORDEN_ANULADA", (await VirtualPayAsync(provider, OwnerRefund, id, clave)).Codigo);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
            var igualAlCierre = Guid.NewGuid();
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider,
                Seal(provider, new(orden.Referencia, id, igualAlCierre, orden.Importe, orden.Moneda, clock.GetUtcNow())))).Codigo);
            Assert.Equal("MOTIVO_NO_ACREDITADO", (await ProposeRefundAsync(provider, AdminRefund, id, igualAlCierre, historica: false)).Codigo);
            Assert.Equal("MOTIVO_NO_ACREDITADO", (await ProposeRefundAsync(provider, AdminRefund, id, igualAlCierre, historica: false,
                motivo: MotivoDevolucionSat.CobroDuplicadoAcreditado)).Codigo);
            clock.Advance(TimeSpan.FromSeconds(1));
            var referencia = Guid.NewGuid();
            var comprobante = Seal(provider, new(orden.Referencia, id, referencia, orden.Importe, orden.Moneda, clock.GetUtcNow()));
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, comprobante)).Codigo);
            var pendientes = await RefundAsync(provider, r => r.TardiosAsync(AdminRefund, Ct));
            Assert.Contains(pendientes, x => x.Cobro == referencia);
            var evaluada = await ProposeRefundAsync(provider, AdminRefund, id, referencia, historica: false);
            Assert.True(evaluada.Exito, evaluada.Codigo);
            var caso = await RefundCaseAsync(provider, id);
            Assert.True((await ManageRefundAsync(provider, caso, "Autorizar")).Exito);
            var pago = Assert.Single(await RefundAsync(provider, r => r.BandejaVirtualAsync(CashRefund, Ct)));
            Assert.True((await RefundAsync(provider, r => r.EjecutarVirtualAsync(CashRefund, caso.Id, pago.Clave, Guid.NewGuid(), Ct))).Exito);
            var fin = await ReadAsync(provider, id);
            Assert.Equal(EstadoExpediente.CerradaSinPago, fin.Expediente.Estado);
            Assert.Null(fin.PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, OwnerRefund));
        }, administracion: true);

    [LocalDbFact]
    public Task VirtualSatRefundValidatesCategoryOnEvaluationAuthorizationAndExecution() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            await AddRefundPeopleAsync(provider);
            var id = (await CreateAsync(provider, OwnerRefund, acts[0])).ExpedienteId!.Value;
            var anterior = (await EmitirAsync(provider, OwnerRefund, id, Guid.NewGuid())).Orden!;
            Assert.True((await OperarAsync(provider, Operacion(anterior, AccionSatV2.Anular))).Exito);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == id).ExecuteUpdateAsync(u => u.SetProperty(x => x.PagoVirtual, true));
            var vigente = await VirtualPayAsync(provider, OwnerRefund, id, Guid.NewGuid());
            Assert.Equal("PAGO_CONFIRMADO", vigente.Codigo);
            var antes = await ReadAsync(provider, id);
            clock.Advance(TimeSpan.FromSeconds(1));
            var referencia = Guid.NewGuid();
            var evidencia = Seal(provider, new(anterior.Referencia, id, referencia, anterior.Importe, anterior.Moneda, clock.GetUtcNow()));
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, evidencia)).Codigo);
            Assert.Equal("MOTIVO_NO_ACREDITADO", (await ProposeRefundAsync(provider, AdminRefund, id, referencia, historica: false)).Codigo);
            var motivo = MotivoDevolucionSat.CobroDuplicadoAcreditado;
            Assert.False((await ProposeRefundAsync(provider, AdminRefund, id, vigente.Orden!.Comprobante, false, motivo)).Exito);
            Assert.True((await ProposeRefundAsync(provider, AdminRefund, id, referencia, false, motivo)).Exito);
            var caso = await RefundCaseAsync(provider, id);
            Task CambiarMotivo(MotivoDevolucionSat categoria) => db.DevolucionesSatV2.Where(x => x.Id == caso.Id)
                .ExecuteUpdateAsync(u => u.SetProperty(x => x.MotivoControlado, categoria));
            await CambiarMotivo(MotivoDevolucionSat.CobroTardioSolicitudCerrada);
            Assert.False((await ManageRefundAsync(provider, caso, "Autorizar")).Exito);
            await CambiarMotivo(motivo);
            Assert.True((await ManageRefundAsync(provider, caso, "Autorizar")).Exito);
            var pendiente = Assert.Single(await RefundAsync(provider, r => r.BandejaVirtualAsync(CashRefund, Ct)));
            Task<ResultadoDevolucion> Attempt() =>
                RefundAsync(provider, r => r.EjecutarVirtualAsync(CashRefund, caso.Id, pendiente.Clave, Guid.NewGuid(), Ct));
            await CambiarMotivo(MotivoDevolucionSat.CobroTardioSolicitudCerrada);
            Assert.False((await Attempt()).Exito);
            await CambiarMotivo(motivo);
            Assert.Equal("COMPLETADA", (await Attempt()).Codigo);
            Assert.Equal("COMPLETADA", (await Attempt()).Codigo);
            var despues = await ReadAsync(provider, id);
            Assert.Equal((antes.OrdenId, antes.PagoConfirmadoUtc, antes.PlazoHastaUtc, antes.Expediente.Estado),
                (despues.OrdenId, despues.PagoConfirmadoUtc, despues.PlazoHastaUtc, despues.Expediente.Estado));
            Assert.Equal(id, Assert.Single(await SlotsAsync(provider, OwnerRefund)));
        }, administracion: true);

    private static Task<ResultadoSat> VirtualPayAsync(ServiceProvider provider, string owner, Guid id, Guid clave) =>
        WithSatAsync(provider, s => s.PagarVirtualAsync(owner, id, clave, Guid.NewGuid(), Ct));

    private static async Task<T> WithSatAsync<T>(ServiceProvider provider, Func<PagosSatV2, Task<T>> operar)
    {
        await using var scope = provider.CreateAsyncScope();
        return await operar(scope.ServiceProvider.GetRequiredService<PagosSatV2>());
    }

    private static void AssertPdfFinanciero(DatosConstanciaFinanciera datos, string estado)
    {
        using var stream = new MemoryStream(ConstanciasFinancieras.Crear(datos));
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        var page = pdf.Pages[0];
        var texto = CertificationPdfTests.TextoConstancia(page);
        Assert.Contains(ConstanciasFinancieras.Leyenda, texto);
        Assert.Contains(datos.Referencia.ToString("D"), texto);
        Assert.Contains(datos.Expediente, texto);
        Assert.Contains("13.40 PEN", texto);
        Assert.Contains("UTC-05:00", texto);
        Assert.Contains(estado, texto);
        Assert.Null(page.Elements.GetDictionary("/Resources")?.Elements.GetDictionary("/XObject"));
    }
}
