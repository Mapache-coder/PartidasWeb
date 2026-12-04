using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed partial class CitizenRequestsSqlTests
{
    private const string CatalogMigration = "20261202174517_RegistryCatalogV2";
    private const string RequestsMigration = "20261202182716_CitizenRequestsV2";
    private static readonly CancellationToken Ct = CancellationToken.None;

    [LocalDbFact]
    public Task IncrementalMigrationAndConcurrentRequestsPreserveCatalogAndEnforceSqlLimits() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "fixture-cuatro-cupos";
            Assert.True((await CreateAsync(provider, owner, acts[0])).Exito);
            Assert.True((await CreateAsync(provider, owner, acts[1])).Exito);
            var final = await RaceAsync(() => CreateAsync(provider, owner, acts[2]), () => CreateAsync(provider, owner, acts[3]));
            Assert.Single(final, x => x.Codigo == "CREADA");
            Assert.Single(final, x => x.Codigo == "CUPO_AGOTADO");

            const string another = "fixture-duplicidad";
            var duplicate = await RaceAsync(() => CreateAsync(provider, another, acts[0]), () => CreateAsync(provider, another, acts[0]));
            Assert.Single(duplicate, x => x.Codigo == "CREADA");
            Assert.Single(duplicate, x => x.Codigo == "SOLICITUD_ACTIVA_DUPLICADA");
            Assert.Equal("ACTA_NO_ELEGIBLE", (await CreateAsync(provider, another, acts[4])).Codigo);
            Assert.Equal("ACTA_NO_ELEGIBLE", (await CreateAsync(provider, another, Guid.NewGuid())).Codigo);

            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var expected = await db.SolicitudesCiudadanas.Include(x => x.Expediente).ToListAsync();
            Assert.Equal(4, expected.Count);
            Assert.All(expected, request =>
            {
                Assert.Equal(1, request.Copias);
                Assert.Equal(13.40m, request.Importe);
                Assert.Equal("PEN", request.Moneda);
                Assert.Equal(clock.GetUtcNow().AddMinutes(15), request.ReservaHastaUtc);
                Assert.Equal(request.ActaRegistralId, request.Expediente.ActaRegistralId);
            });
            Assert.Equal(5, await db.ActasRegistrales.CountAsync());
            Assert.Equal(5, await db.Expedientes.CountAsync());
            Assert.Equal(4, await db.CuposSolicitudes.CountAsync());
            Assert.Empty(await db.PagosSat.ToListAsync());
            var illegal = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.CuposSolicitudes SET Posicion = 4 WHERE SolicitanteId = {owner}"));
            Assert.Equal(547, illegal.Number);
            var duplicateSlot = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.CuposSolicitudes SET Posicion = 1 WHERE SolicitanteId = {owner} AND Posicion = 2"));
            Assert.Contains(duplicateSlot.Number, new[] { 2601, 2627 });
            var migrator = db.GetService<IMigrator>();
            var rollback = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(CatalogMigration));
            Assert.Equal(51066, rollback.Number);
        });

    [LocalDbFact]
    public Task UncertainReservationRetainsSlotAndLatePaymentSurvivesConcurrentClosure() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "fixture-conciliacion";
            var clave = Guid.NewGuid();
            var created = (await CreateAsync(provider, owner, acts[0], clave)).ExpedienteId!.Value;
            var order = Guid.NewGuid();
            var association = await FactAsync(provider, clock, created, order, TipoHechoSolicitud.OrdenAsociada);
            Assert.True((await ApplyAsync(provider, association)).Exito);
            var uncertain = await FactAsync(provider, clock, created, order, TipoHechoSolicitud.PagoIncierto);
            Assert.True((await ApplyAsync(provider, uncertain)).Exito);
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.Equal("SOLICITUD_ACTIVA_DUPLICADA", (await CreateAsync(provider, owner, acts[0])).Codigo);
            Assert.Single(await SlotsAsync(provider, owner));

            var absence = await FactAsync(provider, clock, created, order, TipoHechoSolicitud.AusenciaDefinitiva);
            var late = await FactAsync(provider, clock, created, order, TipoHechoSolicitud.PagoConfirmado);
            var results = await RaceAsync(() => ApplyAsync(provider, absence), () => ApplyAsync(provider, late));
            Assert.Contains(results, x => x.Codigo == "CONCILIACION_EXCEPCIONAL");
            var state = await ReadAsync(provider, created);
            Assert.True(state.ConciliacionExcepcional);
            Assert.Null(state.PlazoHastaUtc);
            Assert.DoesNotContain(results, x => x.Estado == EstadoExpediente.Pagada);
            Assert.Equal("CONCILIACION_EXCEPCIONAL", (await ApplyAsync(provider, late)).Codigo);
            await using (var scope = provider.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
                var count = await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE Referencia = {late.Referencia} AND Correlacion = {late.Correlacion}").SingleAsync();
                Assert.Equal(1, count);
                Assert.Contains(await db.AuditoriaLogs.ToListAsync(), x => x.CorrelationId == late.Correlacion &&
                    x.Resultado == ResultadoAuditoria.Pendiente && x.CodigoError == "CONCILIACION_EXCEPCIONAL");
            }

            // A second order progresses without uncertainty and exercises repeatable closure.
            var renewed = (await CreateAsync(provider, owner, acts[1], clave: Guid.NewGuid())).ExpedienteId!.Value;
            var secondOrder = Guid.NewGuid();
            Assert.True((await ApplyAsync(provider, await FactAsync(provider, clock, renewed, secondOrder, TipoHechoSolicitud.OrdenAsociada))).Exito);
            clock.Advance(TimeSpan.FromMinutes(15));
            var close = await FactAsync(provider, clock, renewed, secondOrder, TipoHechoSolicitud.AusenciaDefinitiva);
            Assert.Equal(EstadoExpediente.CerradaSinPago, (await ApplyAsync(provider, close)).Estado);
            var next = await CreateAsync(provider, owner, acts[1]);
            Assert.Equal("CREADA", next.Codigo);
            Assert.Equal(EstadoExpediente.CerradaSinPago, (await ApplyAsync(provider, close)).Estado);
            Assert.Contains(await SlotsAsync(provider, owner), x => x == next.ExpedienteId);
            Assert.Equal(created, (await CreateAsync(provider, owner, acts[0], clave)).ExpedienteId);
            Assert.Equal("CLAVE_EN_USO", (await CreateAsync(provider, owner, acts[2], clave)).Codigo);

            var withoutOrder = (await CreateAsync(provider, "fixture-sin-orden", acts[0])).ExpedienteId!.Value;
            var earlyAbsence = await FactAsync(provider, clock, withoutOrder, null, TipoHechoSolicitud.AusenciaDefinitiva);
            Assert.Equal("TRANSICION_NO_PERMITIDA", (await ApplyAsync(provider, earlyAbsence)).Codigo);
            clock.Advance(TimeSpan.FromMinutes(15));
            Assert.Single(await SlotsAsync(provider, "fixture-sin-orden"));
            var noOrderEvidence = await FactAsync(provider, clock, withoutOrder, null, TipoHechoSolicitud.AusenciaDefinitiva);
            Assert.Equal(EstadoExpediente.CerradaSinPago, (await ApplyAsync(provider, noOrderEvidence)).Estado);
            Assert.Empty(await SlotsAsync(provider, "fixture-sin-orden"));
        });

    [LocalDbFact]
    public Task OrderAssociationRejectsUncertaintyAndReplacementAndSerializesRaces() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "fixture-orden";
            var uncertainId = (await CreateAsync(provider, owner, acts[0])).ExpedienteId!.Value;
            var uncertain = await FactAsync(provider, clock, uncertainId, null, TipoHechoSolicitud.PagoIncierto);
            Assert.True((await ApplyAsync(provider, uncertain)).Exito);
            var forbidden = await FactAsync(provider, clock, uncertainId, Guid.NewGuid(), TipoHechoSolicitud.OrdenAsociada);
            Assert.Equal("TRANSICION_NO_PERMITIDA", (await ApplyAsync(provider, forbidden)).Codigo);
            Assert.Null((await ReadAsync(provider, uncertainId)).OrdenId);

            var contested = (await CreateAsync(provider, owner, acts[1])).ExpedienteId!.Value;
            var order = Guid.NewGuid();
            var association = await FactAsync(provider, clock, contested, order, TipoHechoSolicitud.OrdenAsociada);
            var uncertainDuringAssociation = await FactAsync(provider, clock, contested, null, TipoHechoSolicitud.PagoIncierto);
            var outcomes = await RaceAsync(() => ApplyAsync(provider, association), () => ApplyAsync(provider, uncertainDuringAssociation));
            Assert.Single(outcomes, result => result.Exito);
            var state = await ReadAsync(provider, contested);
            if (outcomes[0].Exito)
            {
                Assert.Equal(order, state.OrdenId);
                Assert.False(state.PagoIncierto);
                Assert.True((await ApplyAsync(provider, association)).Exito);
            }
            else
            {
                Assert.Null(state.OrdenId);
                Assert.True(state.PagoIncierto);
                var fresh = await FactAsync(provider, clock, contested, order, TipoHechoSolicitud.OrdenAsociada);
                Assert.Equal("TRANSICION_NO_PERMITIDA", (await ApplyAsync(provider, fresh)).Codigo);
            }

            var paidId = (await CreateAsync(provider, owner, acts[2])).ExpedienteId!.Value;
            var originalOrder = Guid.NewGuid();
            var original = await FactAsync(provider, clock, paidId, originalOrder, TipoHechoSolicitud.OrdenAsociada);
            Assert.True((await ApplyAsync(provider, original)).Exito);
            var boundUncertainty = await FactAsync(provider, clock, paidId, originalOrder, TipoHechoSolicitud.PagoIncierto);
            Assert.True((await ApplyAsync(provider, boundUncertainty)).Exito);
            var replacement = await FactAsync(provider, clock, paidId, Guid.NewGuid(), TipoHechoSolicitud.OrdenAsociada);
            Assert.Equal("TRANSICION_NO_PERMITIDA", (await ApplyAsync(provider, replacement)).Codigo);
            Assert.Equal(originalOrder, (await ReadAsync(provider, paidId)).OrdenId);
            var payment = await FactAsync(provider, clock, paidId, originalOrder, TipoHechoSolicitud.PagoConfirmado);
            Assert.Equal(EstadoExpediente.Pagada, (await ApplyAsync(provider, payment)).Estado);
            var freshReplacement = await FactAsync(provider, clock, paidId, replacement.OrdenId, TipoHechoSolicitud.OrdenAsociada);
            var paidRace = await RaceAsync(() => ApplyAsync(provider, freshReplacement), () => ApplyAsync(provider, original));
            Assert.Equal("TRANSICION_NO_PERMITIDA", paidRace[0].Codigo);
            Assert.True(paidRace[1].Exito);
            var paid = await ReadAsync(provider, paidId);
            Assert.Equal(originalOrder, paid.OrdenId);
            Assert.Equal(payment.OcurridoUtc, paid.PagoConfirmadoUtc);
            Assert.Equal(3, (await SlotsAsync(provider, owner)).Length);

            await using var scope = provider.CreateAsyncScope();
            var quotes = scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
            Assert.Null(await quotes.CotizarAsync(uncertainId, Guid.NewGuid(), Ct));
            Assert.Null(await quotes.CotizarAsync(contested, Guid.NewGuid(), Ct));
            Assert.Null(await quotes.CotizarAsync(paidId, Guid.NewGuid(), Ct));
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var evidence = await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.HechosSolicitudes WHERE ExpedienteId = {paidId}").SingleAsync();
            Assert.Equal(3, evidence);
        });

    [LocalDbFact]
    public Task VerifiedFactsSetDeadlineOnceAndReleaseOnlyOnTerminalEvents() =>
        WithDatabaseAsync(async (provider, clock, acts) =>
        {
            const string owner = "fixture-entrega";
            foreach (var (acta, last) in new[]
            {
                (acts[0], TipoHechoSolicitud.Publicacion),
                (acts[1], TipoHechoSolicitud.DevolucionCompletada)
            })
            {
                var id = (await CreateAsync(provider, owner, acta)).ExpedienteId!.Value;
                await using var quoteScope = provider.CreateAsyncScope();
                var quoteService = quoteScope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>();
                var correlacion = Guid.NewGuid();
                var quote = Assert.IsType<CotizacionSolicitud>(await quoteService.CotizarAsync(id, correlacion, Ct));
                Assert.Equal((id, 13.40m, "PEN", correlacion), (quote.ExpedienteId, quote.Importe, quote.Moneda, quote.Correlacion));
                Assert.Equal((await ReadAsync(provider, id)).Revision, quote.Revision);
                var legacyFlow = new RegistroCivilPersistenceService(quoteScope.ServiceProvider.GetRequiredService<AuditoriaDbContext>());
                var skipped = await legacyFlow.TransitionExpedienteAsync(id, EstadoExpediente.EnRevision, new OperationContext(correlacion, null));
                Assert.Equal(PersistenceFailure.NotFound, skipped.Failure);
                var order = Guid.NewGuid();
                var association = await FactAsync(provider, clock, id, order, TipoHechoSolicitud.OrdenAsociada);
                Assert.Equal("TARIFA_NO_COINCIDE", (await ApplyAsync(provider, association with { Importe = 0.01m })).Codigo);
                Assert.True((await ApplyAsync(provider, association)).Exito);
                var payment = await FactAsync(provider, clock, id, order, TipoHechoSolicitud.PagoConfirmado);
                Assert.Equal("CONFLICTO_CONCURRENCIA", (await ApplyAsync(provider, payment with { Revision = Guid.NewGuid() })).Codigo);
                Assert.Equal("ORDEN_NO_VINCULADA", (await ApplyAsync(provider, payment with { OrdenId = Guid.NewGuid() })).Codigo);
                var early = await FactAsync(provider, clock, id, order, last);
                Assert.Equal("TRANSICION_NO_PERMITIDA", (await ApplyAsync(provider, early)).Codigo);
                Assert.Equal(EstadoExpediente.Pagada, (await ApplyAsync(provider, payment)).Estado);
                clock.Advance(TimeSpan.FromMinutes(1));
                Assert.Equal(EstadoExpediente.Pagada, (await ApplyAsync(provider, payment)).Estado);
                var confirmed = await ReadAsync(provider, id);
                Assert.Equal(payment.OcurridoUtc, confirmed.PagoConfirmadoUtc);
                Assert.Equal(payment.OcurridoUtc.AddHours(48), confirmed.PlazoHastaUtc);
                Assert.Contains(id, await SlotsAsync(provider, owner));
                var terminal = await FactAsync(provider, clock, id, order, last);
                Assert.Equal("TRANSICION_NO_PERMITIDA", (await ApplyAsync(provider, terminal)).Codigo);
                Assert.Contains(id, await SlotsAsync(provider, owner));
                Assert.Null(await quoteService.CotizarAsync(id, correlacion, Ct));
                Assert.Equal(confirmed.PlazoHastaUtc, (await ReadAsync(provider, id)).PlazoHastaUtc);
            }
        });

    private static async Task<ResultadoSolicitud> CreateAsync(ServiceProvider provider, string owner, Guid act, Guid? clave = null)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>().CrearAsync(owner, act, clave ?? Guid.NewGuid(), true, Ct);
    }

    private static async Task<ResultadoSolicitud> ApplyAsync(ServiceProvider provider, HechoVerificadoSolicitud fact)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SolicitudesCiudadanas>().AplicarAsync(fact, Ct);
    }

    private static async Task<HechoVerificadoSolicitud> FactAsync(ServiceProvider provider, TimeProvider clock, Guid id,
        Guid? order, TipoHechoSolicitud type)
    {
        var request = await ReadAsync(provider, id);
        var priced = type is TipoHechoSolicitud.OrdenAsociada or TipoHechoSolicitud.PagoConfirmado;
        return new(id, type, Guid.NewGuid(), order, clock.GetUtcNow(), request.Revision, Guid.NewGuid(),
            priced ? 13.40m : null, priced ? "PEN" : null);
    }

    private static async Task<SolicitudCiudadana> ReadAsync(ServiceProvider provider, Guid id)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().SolicitudesCiudadanas.AsNoTracking()
            .Include(x => x.Expediente).SingleAsync(x => x.ExpedienteId == id);
    }

    private static async Task<Guid[]> SlotsAsync(ServiceProvider provider, string owner)
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().CuposSolicitudes
            .Where(x => x.SolicitanteId == owner).Select(x => x.ExpedienteId).ToArrayAsync();
    }

    private static async Task<ResultadoSolicitud[]> RaceAsync(params Func<Task<ResultadoSolicitud>>[] operations)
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

    private static async Task WithDatabaseAsync(Func<ServiceProvider, TestClock, Guid[], Task> test,
        bool sat = false, bool atencion = false, bool certificacion = false, bool devoluciones = false, bool comunicaciones = false,
        bool mailpit = false, bool administracion = false)
    {
        comunicaciones |= administracion;
        devoluciones |= comunicaciones;
        certificacion |= devoluciones;
        const string server = @"(localdb)\MSSQLLocalDB";
        var name = $"PartidasWeb_SolicitudesTest_{Guid.NewGuid():N}";
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = server, InitialCatalog = "master", IntegratedSecurity = true, Encrypt = false, Pooling = false
        };
        await using var master = new SqlConnection(connection.ConnectionString);
        await master.OpenAsync();
        await using var check = master.CreateCommand();
        check.CommandText = "SELECT CAST(SERVERPROPERTY('IsLocalDB') AS int)";
        Assert.Equal(1, await check.ExecuteScalarAsync());
        await using var create = master.CreateCommand();
        create.CommandText = $"CREATE DATABASE [{name}]";
        await create.ExecuteNonQueryAsync();
        var privateRoot = Path.Combine(Path.GetTempPath(), $"PartidasWeb-AtencionTest-{Guid.NewGuid():N}");
        try
        {
            connection.InitialCatalog = name;
            var clock = new TestClock();
            var services = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock)
                .AddSingleton<PortalAuditWriter>().AddScoped<SolicitudesCiudadanas>()
                .AddScoped<PagosSatV2>()
                .AddSingleton<RecibosSatSimulados>()
                .AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider())
                .AddDbContext<AuditoriaDbContext>(x => x.UseSqlServer(connection.ConnectionString))
                .AddDbContext<IdentityDbContext>(x => x.UseSqlServer(connection.ConnectionString,
                    sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")));
            if (atencion || certificacion)
            {
                var storage = new RegistryCatalogOptions { PrivateRoot = privateRoot, FictionalCitizenSearch = administracion };
                var files = new PrivateRegistryFiles(new AtencionTestEnvironment(), storage);
                services.AddSingleton(storage).AddSingleton(files).AddSingleton(new AtencionDigitalOptions { MaxPdfBytes = 1024 })
                    .AddScoped<RegistryOriginals>().AddScoped<AtencionPagadaService>();
            }
            if (certificacion)
                services.AddSingleton(new CertificacionOptions { UrlPublicaBase = "https://cert.example.test/demo/" })
                    .AddSingleton<PdfEmisionSimulada>().AddScoped<CertificacionSimulada>();
            if (devoluciones)
                services.AddScoped<DevolucionesSat>().AddScoped<ImposibilidadEmision>()
                    .AddScoped<AvisosOperativos>().AddScoped<DestinatariosHitos>();
            if (comunicaciones)
            {
                services.AddScoped<AvisosOperativos>().AddScoped<DestinatariosHitos>().AddScoped<HitosComunicaciones>().AddScoped<DespachoCorreoTramite>();
                if (mailpit)
                    services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new IdentityMailOptions
                    {
                        Enabled = true, Provider = "Mailpit", Host = "127.0.0.1", Port = MailpitPruebas.PuertoSmtp,
                        Sender = "demo@example.test", PublicOrigin = "http://localhost"
                    })).AddScoped<ICorreoOperativo, SmtpIdentityMail>();
                else
                    services.AddSingleton<CorreoTramitePrueba>().AddSingleton<ICorreoOperativo>(sp => sp.GetRequiredService<CorreoTramitePrueba>());
            }
            if (administracion)
            {
                services.AddV2Identity(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
                services.AddSingleton<TimeProvider>(clock).AddScoped<PersonalMunicipal>().AddScoped<ConsultasAdministrativas>();
                services.AddPortalAccess();
                services.AddScoped<MvcWorkflowServices>().AddScoped<CatalogoRegistral>().AddScoped<ImportacionCatalogo>();
            }
            await using var provider = services.BuildServiceProvider();
            var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
            await using (var scope = provider.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
                var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
                await identity.Database.MigrateAsync();
                var identityHistory = (await identity.Database.GetAppliedMigrationsAsync()).ToArray();
                var migrator = db.GetService<IMigrator>();
                await migrator.MigrateAsync(CatalogMigration);
                var legacy = Guid.NewGuid();
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.Expedientes (ExpedienteId, NumeroExpediente, CiudadanoId, TipoActa, Estado, FechaCreacionUtc, FechaActualizacionUtc)
                    VALUES ({legacy}, 'HEREDADO', '80000001', 'Nacimiento', 'Borrador', SYSUTCDATETIME(), SYSUTCDATETIME())
                    """);
                foreach (var (id, index) in ids.Select((id, index) => (id, index)))
                {
                    var tipo = ((TipoActa)(index % 3)).ToString();
                    await db.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT dbo.ActasRegistrales (ActaRegistralId, TipoActa, NumeroActa, Anio, TitularPrincipal, VisibleEnConsulta, FechaRegistroUtc)
                        VALUES ({id}, {tipo}, {index.ToString()}, 2026, 'Titular ficticio', {index != 4}, SYSUTCDATETIME())
                        """);
                }
                if (administracion)
                    await db.Database.ExecuteSqlInterpolatedAsync($"""
                        UPDATE dbo.ActasRegistrales SET TitularSecundario = 'Dato secundario heredado' WHERE ActaRegistralId = {ids[3]}
                        """);
                var history = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
                await migrator.MigrateAsync(RequestsMigration);
                Assert.Equal(history.Append(RequestsMigration), await db.Database.GetAppliedMigrationsAsync());
                Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                Assert.Equal("80000001", (await db.Expedientes.AsNoTracking().SingleAsync()).CiudadanoId);
                Assert.False(await db.SolicitudesCiudadanas.AnyAsync());
                if (sat || atencion || certificacion)
                {
                    var legacyPayment = new PagoSat
                    {
                        ExpedienteId = legacy, IdempotencyKey = "LEGADO", OrdenSatRef = "ORDEN-LEGADA",
                        Importe = 13.40m, Estado = EstadoPagoSat.Confirmada
                    };
                    db.PagosSat.Add(legacyPayment);
                    await db.SaveChangesAsync();
                    const string satMigration = "20261202222835_SimulatedSatPaymentsV2";
                    await migrator.MigrateAsync(satMigration);
                    Assert.Equal(history.Append(RequestsMigration).Append(satMigration), await db.Database.GetAppliedMigrationsAsync());
                    Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                    Assert.Equal(5, await db.ActasRegistrales.CountAsync());
                    Assert.Equal("80000001", (await db.Expedientes.AsNoTracking().SingleAsync()).CiudadanoId);
                    var preserved = await db.PagosSat.AsNoTracking().SingleAsync(x => x.PagoSatId == legacyPayment.PagoSatId);
                    Assert.Equal(("ORDEN-LEGADA", EstadoPagoSat.Confirmada), (preserved.OrdenSatRef, preserved.Estado));
                    if (atencion || certificacion)
                    {
                        const string migration = "20261203005228_PaidRequestProcessingV2";
                        await migrator.MigrateAsync(migration);
                        Assert.Equal(history.Append(RequestsMigration).Append(satMigration).Append(migration),
                            await db.Database.GetAppliedMigrationsAsync());
                        Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                        Assert.Equal(5, await db.ActasRegistrales.CountAsync());
                        if (certificacion)
                        {
                            var cert = db.Database.GetMigrations().Single(x => x.EndsWith("_SimulatedCertificationDeliveryV2", StringComparison.Ordinal));
                            await migrator.MigrateAsync(cert);
                            Assert.Equal(history.Append(RequestsMigration).Append(satMigration).Append(migration).Append(cert),
                                await db.Database.GetAppliedMigrationsAsync());
                            Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                            if (devoluciones)
                            {
                                var refund = db.Database.GetMigrations().Single(x => x.EndsWith("_SimulatedSatRefundsV2", StringComparison.Ordinal));
                                await migrator.MigrateAsync(refund);
                                Assert.Equal(history.Append(RequestsMigration).Append(satMigration).Append(migration).Append(cert).Append(refund),
                                    await db.Database.GetAppliedMigrationsAsync());
                                Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                                Assert.Equal(5, await db.ActasRegistrales.CountAsync());
                                if (comunicaciones)
                                {
                                    var avisos = db.Database.GetMigrations().Single(x => x.EndsWith("_WorkflowNotificationsV2", StringComparison.Ordinal));
                                    var obligaciones = db.Database.GetMigrations().Single(x => x.EndsWith("_NotificationObligationsV2", StringComparison.Ordinal));
                                    await migrator.MigrateAsync(obligaciones);
                                    Assert.Equal(history.Append(RequestsMigration).Append(satMigration).Append(migration).Append(cert).Append(refund).Append(avisos).Append(obligaciones),
                                        await db.Database.GetAppliedMigrationsAsync());
                                    Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                                    Assert.Equal(5, await db.ActasRegistrales.CountAsync());
                                    if (administracion)
                                    {
                                        var audit = db.Database.GetMigrations().Single(x => x.EndsWith("_AdministrativeAuditV2", StringComparison.Ordinal));
                                        await migrator.MigrateAsync(audit);
                                        Assert.Equal(history.Append(RequestsMigration).Append(satMigration).Append(migration).Append(cert).Append(refund).Append(avisos).Append(obligaciones).Append(audit),
                                            await db.Database.GetAppliedMigrationsAsync());
                                        Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
                                    }
                                }
                            }
                        }
                    }
                }
                await migrator.MigrateAsync();
                Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
            }
            await test(provider, clock, ids);
        }
        finally
        {
            await using var drop = master.CreateCommand();
            drop.CommandText = $"DROP DATABASE [{name}]";
            await drop.ExecuteNonQueryAsync();
            if (Directory.Exists(privateRoot))
            {
                foreach (var file in Directory.EnumerateFiles(privateRoot))
                    File.Delete(file);
                Directory.Delete(privateRoot);
            }
        }
    }

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        internal void Advance(TimeSpan amount) => now += amount;
    }

    private sealed class LocalDbFactAttribute : FactAttribute
    {
        public LocalDbFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("PARTIDAS_RUN_LOCALDB_REQUEST_TEST") != "1")
                Skip = "Requiere LocalDB desechable.";
        }
    }
}
