using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.DataProtection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    [LocalDbFact]
    public Task SatConcurrentIssueChargeAndReplaysKeepOnePaymentAndDeadline() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "solicitante-pago";
            var expediente = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var issueKey = Guid.NewGuid();
            var orders = await SatRaceAsync(() => EmitirAsync(provider, owner, expediente, issueKey),
                () => EmitirAsync(provider, owner, expediente, Guid.NewGuid()));
            var orden = Assert.IsType<OrdenSatVista>(orders[0].Orden);
            Assert.Equal(orden.Referencia, orders[1].Orden?.Referencia);
            Assert.Equal(clock.GetUtcNow().AddMinutes(15), orden.VenceUtc);
            Assert.All(orden.Referencia, digit => Assert.True(char.IsAsciiDigit(digit)));
            Assert.Equal(24, orden.Referencia.Length);
            var cobrar = Operacion(orden, AccionSatV2.Cobrar);
            Assert.Equal("TARIFA_NO_COINCIDE", (await OperarAsync(provider, cobrar with { Importe = 0.10m })).Codigo);
            Assert.Equal("TARIFA_NO_COINCIDE", (await OperarAsync(provider, cobrar with { Moneda = "USD" })).Codigo);
            Assert.Equal("RECURSO_NO_DISPONIBLE", (await OperarAsync(provider, cobrar with { ExpedienteId = Guid.NewGuid() })).Codigo);
            var results = await SatRaceAsync(() => OperarAsync(provider, cobrar),
                () => OperarAsync(provider, cobrar with { Clave = Guid.NewGuid(), Correlacion = Guid.NewGuid() }));
            Assert.All(results, x => Assert.Equal("PAGO_CONFIRMADO", x.Codigo));
            Assert.Equal(results[0].Orden!.Comprobante, results[1].Orden!.Comprobante);
            Assert.Equal("CLAVE_EN_USO", (await OperarAsync(provider, cobrar with { Accion = AccionSatV2.Anular })).Codigo);
            Assert.False((await OperarAsync(provider, Operacion(orden, AccionSatV2.Anular))).Exito);
            Assert.Equal(orden.Referencia, (await EmitirAsync(provider, owner, expediente, Guid.NewGuid())).Orden?.Referencia);
            clock.Advance(TimeSpan.FromMinutes(30));
            Assert.Equal(results[0].Orden!.Comprobante, (await OperarAsync(provider, cobrar)).Orden!.Comprobante);
            var solicitud = await ReadAsync(provider, expediente);
            Assert.Equal(EstadoExpediente.Pagada, solicitud.Expediente.Estado);
            Assert.Equal(solicitud.PagoConfirmadoUtc!.Value.AddHours(48), solicitud.PlazoHastaUtc);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var pago = Assert.Single(await db.CobrosSatV2.ToListAsync());
            Assert.Equal(pago.FechaUtc, solicitud.PagoConfirmadoUtc);
            Assert.Equal(TimeSpan.Zero, pago.FechaUtc.Offset);
            Assert.Single(await db.OrdenesSatV2.ToListAsync());
            var rollback = await Assert.ThrowsAsync<SqlException>(() => db.GetService<IMigrator>().MigrateAsync(RequestsMigration));
            Assert.Equal(51067, rollback.Number);
        }, sat: true);

    [LocalDbFact]
    public Task SatReissueAndLateReconciliationKeepOriginalReservationAndEvidence() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "solicitante-conciliacion";
            var expediente = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var originalKey = Guid.NewGuid();
            var orden = (await EmitirAsync(provider, owner, expediente, originalKey)).Orden!;
            Assert.Equal("PAGO_INCIERTO", (await OperarAsync(provider, Operacion(orden, AccionSatV2.SimularSinCobroIncierto))).Codigo);
            Assert.Equal(orden.Referencia, (await EmitirAsync(provider, owner, expediente, Guid.NewGuid())).Orden!.Referencia);
            Assert.False((await OperarAsync(provider, Operacion(orden, AccionSatV2.Cobrar))).Exito);
            Assert.Equal("ORDEN_ANULADA", (await OperarAsync(provider, Operacion(orden, AccionSatV2.Conciliar))).Codigo);
            Assert.Contains(expediente, await SlotsAsync(provider, owner));
            clock.Advance(TimeSpan.FromMinutes(10));
            var nueva = (await EmitirAsync(provider, owner, expediente, Guid.NewGuid())).Orden!;
            Assert.NotEqual(orden.Referencia, nueva.Referencia);
            Assert.Equal(orden.VenceUtc, nueva.VenceUtc);
            Assert.Equal(orden.Referencia, (await EmitirAsync(provider, owner, expediente, originalKey)).Orden!.Referencia);
            Assert.Equal("PAGO_INCIERTO", (await OperarAsync(provider, Operacion(nueva, AccionSatV2.SimularCobroIncierto))).Codigo);
            Assert.False((await OperarAsync(provider, Operacion(nueva, AccionSatV2.Anular))).Exito);
            clock.Advance(TimeSpan.FromMinutes(5));
            Assert.False((await OperarAsync(provider, Operacion(nueva, AccionSatV2.Vencer))).Exito);
            var conciliacion = Operacion(nueva, AccionSatV2.Conciliar);
            var tardio = await OperarAsync(provider, conciliacion);
            Assert.Equal("CONCILIACION_EXCEPCIONAL", tardio.Codigo);
            Assert.Equal(tardio.Orden!.Comprobante, (await OperarAsync(provider, conciliacion)).Orden!.Comprobante);
            var request = await ReadAsync(provider, expediente);
            Assert.True(request.ConciliacionExcepcional);
            Assert.Null(request.PlazoHastaUtc);
            Assert.Contains(expediente, await SlotsAsync(provider, owner));
            Assert.Equal(nueva.Referencia, (await EmitirAsync(provider, owner, expediente, Guid.NewGuid())).Orden!.Referencia);
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var saved = Assert.Single(await db.CobrosSatV2.ToListAsync());
            Assert.Equal(tardio.Orden.Comprobante, saved.Referencia);
            Assert.Equal(tardio.Orden.FechaCobroUtc, saved.FechaUtc);
        }, sat: true);

    [LocalDbFact]
    public Task SatLateReceiptsAfterCancellationAndClosureAreAuthenticatedAndIdempotent() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "fixture-evidencia-tardia";
            var firstId = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var old = (await EmitirAsync(provider, owner, firstId, Guid.NewGuid())).Orden!;
            Assert.Equal("ORDEN_ANULADA", (await OperarAsync(provider, Operacion(old, AccionSatV2.Anular))).Codigo);
            var current = (await EmitirAsync(provider, owner, firstId, Guid.NewGuid())).Orden!;
            var activeId = (await ReadAsync(provider, firstId)).OrdenId;
            var first = new SimulatedReceipt(old.Referencia, firstId, Guid.NewGuid(), 13.40m, "PEN", clock.GetUtcNow());

            Assert.Equal("EVIDENCIA_INVALIDA", (await ReceiveAsync(provider, Seal(provider, first, "OtroEmisor"))).Codigo);
            Assert.Equal("EVIDENCIA_INVALIDA", (await ReceiveAsync(provider, Seal(provider, first with { Importe = 9m }))).Codigo);
            Assert.Equal("EVIDENCIA_INVALIDA", (await ReceiveAsync(provider, Seal(provider, first with { Moneda = "USD" }))).Codigo);
            Assert.Equal("EVIDENCIA_INVALIDA", (await ReceiveAsync(provider, Seal(provider, first with { ExpedienteId = Guid.NewGuid() }))).Codigo);
            Assert.Equal("EVIDENCIA_INVALIDA", (await ReceiveAsync(provider, Seal(provider, first with { ReferenciaOrden = "999999999999999999999999" }))).Codigo);
            Assert.Equal("EVIDENCIA_INVALIDA", (await ReceiveAsync(provider, Seal(provider, first with { Transaccion = Guid.Empty }))).Codigo);
            Assert.Equal("EVIDENCIA_NO_TARDIA", (await ReceiveAsync(provider, Seal(provider, first with { ReferenciaOrden = current.Referencia }))).Codigo);

            var envelope = Seal(provider, first);
            var results = await SatRaceAsync(() => ReceiveAsync(provider, envelope), () => ReceiveAsync(provider, envelope));
            Assert.All(results, result => Assert.Equal("CONCILIACION_EXCEPCIONAL", result.Codigo));
            var open = await ReadAsync(provider, firstId);
            Assert.Equal(activeId, open.OrdenId);
            Assert.Equal(EstadoExpediente.PendientePago, open.Expediente.Estado);
            Assert.Null(open.PlazoHastaUtc);
            Assert.Contains(firstId, await SlotsAsync(provider, owner));
            Assert.False((await OperarAsync(provider, Operacion(current, AccionSatV2.Cobrar))).Exito);

            const string other = "fixture-cierre-tardio";
            var closedId = (await CreateAsync(provider, other, acts[1])).ExpedienteId!.Value;
            var expired = (await EmitirAsync(provider, other, closedId, Guid.NewGuid())).Orden!;
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.Equal("ORDEN_ANULADA", (await OperarAsync(provider, Operacion(expired, AccionSatV2.Vencer))).Codigo);
            Assert.Empty(await SlotsAsync(provider, other));
            var second = new SimulatedReceipt(expired.Referencia, closedId, Guid.NewGuid(), 13.40m, "PEN", clock.GetUtcNow());
            Assert.Equal("REFERENCIA_EN_USO", (await ReceiveAsync(provider, Seal(provider, second with { Transaccion = first.Transaccion }))).Codigo);
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ReceiveAsync(provider, Seal(provider, second))).Codigo);
            var closed = await ReadAsync(provider, closedId);
            Assert.Equal(EstadoExpediente.CerradaSinPago, closed.Expediente.Estado);
            Assert.Null(closed.PlazoHastaUtc);
            Assert.Empty(await SlotsAsync(provider, other));

            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            Assert.Empty(await db.CobrosSatV2.ToListAsync());
            var ids = await db.Database.SqlQuery<Guid>($"""
                SELECT Referencia AS [Value] FROM dbo.HechosSolicitudes
                WHERE Tipo = 'PagoConfirmado' AND Resultado = 'CONCILIACION_EXCEPCIONAL'
                    AND Importe = 13.40 AND Moneda = 'PEN' AND Correlacion <> {Guid.Empty}
                """).ToListAsync();
            Assert.Equal(new[] { first.Transaccion, second.Transaccion }.Order(), ids.Order());
            Assert.Contains(await db.OrdenesSatV2.ToListAsync(), x => x.Referencia == current.Referencia && x.Vigente);
        }, sat: true);

    [LocalDbFact]
    public Task SatRollsBackBothModulesAndClosesOnlyVerifiedUnpaidReservations() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "solicitante-vencimiento";
            var expediente = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.OrdenesSatV2 ADD CONSTRAINT CK_Test_SatOrden CHECK ([Importe] < 0)");
            await Assert.ThrowsAsync<DbUpdateException>(() => EmitirAsync(provider, owner, expediente, Guid.NewGuid()));
            Assert.Null((await ReadAsync(provider, expediente)).OrdenId);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.OrdenesSatV2 DROP CONSTRAINT CK_Test_SatOrden");
            var orden = (await EmitirAsync(provider, owner, expediente, Guid.NewGuid())).Orden!;
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.CobrosSatV2 ADD CONSTRAINT CK_Test_SatCobro CHECK ([FechaUtc] < '2000-01-01')");
            await Assert.ThrowsAsync<DbUpdateException>(() => OperarAsync(provider, Operacion(orden, AccionSatV2.Cobrar)));
            var solicitud = await ReadAsync(provider, expediente);
            Assert.Equal(EstadoExpediente.PendientePago, solicitud.Expediente.Estado);
            Assert.Null(solicitud.PlazoHastaUtc);
            Assert.Empty(await db.CobrosSatV2.ToListAsync());
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.CobrosSatV2 DROP CONSTRAINT CK_Test_SatCobro");
            var sinOrden = (await CreateAsync(provider, owner, acts[1])).ExpedienteId!.Value;
            var service = scope.ServiceProvider.GetRequiredService<PagosSatV2>();
            Assert.False(await service.CerrarSinOrdenAsync(sinOrden, Guid.NewGuid(), Ct));
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.True(await service.CerrarSinOrdenAsync(sinOrden, Guid.NewGuid(), Ct));
            Assert.Equal("ORDEN_ANULADA", (await OperarAsync(provider, Operacion(orden, AccionSatV2.Vencer))).Codigo);
            Assert.Empty(await SlotsAsync(provider, owner));
            Assert.False((await EmitirAsync(provider, owner, expediente, Guid.NewGuid())).Exito);
        }, sat: true);

    private static async Task<ResultadoSat> EmitirAsync(ServiceProvider provider, string owner, Guid expediente, Guid clave)
    {
        await using var scope = provider.CreateAsyncScope();
        // These fixtures exercise orders from before the virtual payment cutover.
        var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
        await db.SolicitudesCiudadanas.Where(x => x.ExpedienteId == expediente && x.SolicitanteId == owner && x.PagoVirtual)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.PagoVirtual, false), Ct);
        return await scope.ServiceProvider.GetRequiredService<PagosSatV2>().EmitirAsync(owner, expediente, clave, Guid.NewGuid(), Ct);
    }

    private static async Task<ResultadoSat> OperarAsync(ServiceProvider provider, OperacionSat operation)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PagosSatV2>().OperarAsync(operation, Ct);
    }

    private sealed record SimulatedReceipt(string ReferenciaOrden, Guid ExpedienteId, Guid Transaccion,
        decimal Importe, string Moneda, DateTimeOffset CobradoUtc);

    private static string Seal(ServiceProvider provider, SimulatedReceipt receipt,
        string purpose = "MiPartidaDigital.M04.ReciboSatSimulado.v1") =>
        provider.GetRequiredService<IDataProtectionProvider>().CreateProtector(purpose).Protect(JsonSerializer.Serialize(receipt));

    private static async Task<ResultadoSat> ReceiveAsync(ServiceProvider provider, string envelope)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PagosSatV2>().RecibirEvidenciaTardiaAsync(envelope, Guid.NewGuid(), Ct);
    }

    private static OperacionSat Operacion(OrdenSatVista orden, AccionSatV2 accion) =>
        new(orden.Referencia, orden.ExpedienteId, orden.Importe, orden.Moneda, Guid.NewGuid(), Guid.NewGuid(), accion);

    private static async Task<ResultadoSat[]> SatRaceAsync(params Func<Task<ResultadoSat>>[] operations)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var contenders = operations.Select(async operation =>
        {
            await gate.Task;
            return await operation();
        }).ToArray();
        gate.SetResult();
        return await Task.WhenAll(contenders);
    }
}
