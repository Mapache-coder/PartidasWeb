using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography;
using System.Text;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;
using Xunit.Abstractions;

namespace PartidasWeb.Tests;

public sealed class RegistryUniquenessSqlTests(ITestOutputHelper output)
{
    [LocalDbFact]
    public Task RegistryIndexArbitratesConcurrentInsertsWithoutPartialWrites() =>
        WithDisposableDatabaseAsync(async connection =>
        {
            var options = new DbContextOptionsBuilder<AuditoriaDbContext>().UseSqlServer(connection).Options;
            await using (var schema = new AuditoriaDbContext(options))
                await schema.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();

            var gate = new TwoSaves();
            var concurrent = new DbContextOptionsBuilder<AuditoriaDbContext>(options).AddInterceptors(gate).Options;
            var outcomes = await Task.WhenAll(InsertAsync(concurrent, "\tabc\u00a0"), InsertAsync(concurrent, "ABC"));
            Assert.Equal(1, outcomes.Count(success => success));

            await using var inspection = new AuditoriaDbContext(options);
            var acta = await inspection.ActasRegistrales.AsNoTracking().SingleAsync();
            Assert.Null(acta.ExpedienteId);
            Assert.Null(acta.DocumentoFuenteRef);
            Assert.Equal(8, acta.RowVersion.Length);
            var edit = Form();
            edit.ActaRegistralId = acta.ActaRegistralId;
            edit.TitularPrincipal = "Edición ficticia";
            edit.DniTitularPrincipal = "80000102";
            Assert.True(await new MvcWorkflowServices(inspection).UpdateActaAsync(edit, acta.RowVersion));
            Assert.False(await new MvcWorkflowServices(inspection).UpdateActaAsync(edit, acta.RowVersion));
            var participants = await inspection.Set<ParticipanteRegistral>().AsNoTracking()
                .OrderBy(x => x.Revision).ToListAsync();
            Assert.Equal(2, participants.Count);
            Assert.Equal((1, "80000101"), (participants[0].Revision, participants[0].Dni));
            Assert.Equal((2, "80000102"), (participants[1].Revision, participants[1].Dni));
            Assert.NotEqual(participants[0].PersonaRegistralId, participants[1].PersonaRegistralId);
            Assert.Equal(1, await inspection.ActasRegistrales.CountAsync());
            Assert.Empty(await inspection.Expedientes.ToListAsync());
        });

    [LocalDbFact]
    public Task CatalogNormalizesLegacyNumbersWithoutChangingTheirStoredText() =>
        WithDisposableDatabaseAsync(async connection =>
        {
            const string initial = "20261101024712_InitialAuditoriaDb";
            const string catalog = "20261202174517_RegistryCatalogV2";
            var options = new DbContextOptionsBuilder<AuditoriaDbContext>().UseSqlServer(connection).Options;
            await using var db = new AuditoriaDbContext(options);
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(initial);
            var expediente = Guid.NewGuid();
            var acta = Guid.NewGuid();
            var duplicate = Guid.NewGuid();
            const string original = "\tClávE\t-٠١\u00a0\u3000";
            const string normalized = "CLÁVE\t-٠١";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.Expedientes (ExpedienteId, NumeroExpediente, CiudadanoId, TipoActa, Estado, FechaCreacionUtc, FechaActualizacionUtc)
                VALUES ({expediente}, 'HEREDADO-CLAVE', 'FICTICIO', 'Nacimiento', 'Borrador', SYSUTCDATETIME(), SYSUTCDATETIME())
                """);

            async Task InsertLegacyAsync(Guid id, string number) =>
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.ActasRegistrales (ActaRegistralId, ExpedienteId, TipoActa, NumeroActa, Anio, TitularPrincipal,
                        DocumentoFuenteHash, DocumentoFuenteRef, FechaRegistroUtc)
                    VALUES ({id}, {expediente}, 'Nacimiento', {number}, 2001, 'Titular ficticio', REPLICATE('F', 64), 'REF-LEGADA', SYSUTCDATETIME())
                    """);

            await InsertLegacyAsync(acta, original);
            await InsertLegacyAsync(duplicate, normalized);
            var collision = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(catalog));
            Assert.Equal(51060, collision.Number);
            Assert.Equal([initial], await db.Database.GetAppliedMigrationsAsync());
            Assert.Equal(2, await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.ActasRegistrales").SingleAsync());

            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ActasRegistrales SET NumeroActa = 'SEGUNDA-CLAVE' WHERE ActaRegistralId = {duplicate}");
            await migrator.MigrateAsync(catalog);
            Assert.Equal([initial, catalog], await db.Database.GetAppliedMigrationsAsync());
            var legacy = await db.ActasRegistrales.Where(x => x.ActaRegistralId == acta)
                .Select(x => new { x.NumeroActa, x.ExpedienteId, Key = EF.Property<string>(x, "NumeroActaNormalizado") })
                .SingleAsync();
            Assert.Equal(original, legacy.NumeroActa);
            Assert.Equal(expediente, legacy.ExpedienteId);
            Assert.Equal(normalized, legacy.Key);

            var whitespace = new string(Enumerable.Range(char.MinValue, char.MaxValue + 1)
                .Select(i => (char)i).Where(char.IsWhiteSpace).ToArray());
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ActasRegistrales SET VisibleEnConsulta = 1 WHERE ActaRegistralId = {acta}");
            var services = new MvcWorkflowServices(db);
            Assert.Equal(ResultadoConsultaPublica.Coincidencia, await services.ConsultarActaPublicaAsync(new ActaSearchViewModel
            {
                TipoActa = TipoActa.Nacimiento, Anio = 2001,
                NumeroActa = whitespace[..12] + "cláve\t-٠١" + whitespace[12..]
            }));

            var indexViolation = await Assert.ThrowsAsync<SqlException>(
                () => InsertLegacyAsync(Guid.NewGuid(), "\u2003cláve\t-٠١\r\n"));
            Assert.Contains(indexViolation.Number, new[] { 2601, 2627 });
            Assert.Equal(2, await db.ActasRegistrales.CountAsync());
        });

    [LocalDbFact]
    public Task CatalogMigrationPreservesHistoryAndDemoCorpusHasRealPrivatePdfFiles() =>
        WithDisposableDatabaseAsync(async connection =>
        {
            const string initial = "20261101024712_InitialAuditoriaDb";
            const string catalog = "20261202174517_RegistryCatalogV2";
            var options = new DbContextOptionsBuilder<AuditoriaDbContext>().UseSqlServer(connection).Options;
            var identityOptions = new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(connection,
                sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")).Options;
            await using var identity = new IdentityDbContext(identityOptions);
            await identity.Database.ExecuteSqlRawAsync("""
                CREATE TABLE dbo.__IdentityMigrationsHistory (
                    MigrationId nvarchar(150) NOT NULL PRIMARY KEY, ProductVersion nvarchar(32) NOT NULL
                );
                INSERT dbo.__IdentityMigrationsHistory VALUES ('20261102030253_IdentityInitial', '9.0.0'),
                    ('20261202060821_CitizenIdentityV2', '9.0.0'), ('20261202065446_CitizenSessionInactivity', '9.0.0');
                """);
            var identityHistory = (await identity.Database.GetAppliedMigrationsAsync()).ToArray();
            await using var db = new AuditoriaDbContext(options);
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(initial);
            var expediente = Guid.NewGuid();
            var first = Guid.NewGuid();
            var second = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.Expedientes (ExpedienteId, NumeroExpediente, CiudadanoId, TipoActa, Estado, FechaCreacionUtc, FechaActualizacionUtc)
                VALUES ({expediente}, 'HEREDADO', 'FICTICIO', 'Nacimiento', 'Borrador', SYSUTCDATETIME(), SYSUTCDATETIME())
                """);
            foreach (var (id, number) in new[] { (first, " CLAVE"), (second, "CLAVE") })
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT dbo.ActasRegistrales (ActaRegistralId, ExpedienteId, TipoActa, NumeroActa, Anio, TitularPrincipal, DocumentoFuenteHash, DocumentoFuenteRef, FechaRegistroUtc)
                    VALUES ({id}, {expediente}, 'Nacimiento', {number}, 2001, 'Titular ficticio', REPLICATE('F', 64), 'REF-LEGADA', SYSUTCDATETIME())
                    """);
            var collision = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(catalog));
            Assert.Equal(51060, collision.Number);
            Assert.Equal([initial], await db.Database.GetAppliedMigrationsAsync());
            // Resolve the intentionally seeded collision only in this disposable catalog.
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.ActasRegistrales SET NumeroActa = 'OTRA-CLAVE' WHERE ActaRegistralId = {second}");
            await migrator.MigrateAsync(catalog);
            Assert.Equal([initial, catalog], await db.Database.GetAppliedMigrationsAsync());
            Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
            var legacy = await db.ActasRegistrales.AsNoTracking().OrderBy(x => x.NumeroActa)
                .Select(x => new { x.ActaRegistralId, x.ExpedienteId, x.DocumentoFuenteRef, x.VisibleEnConsulta }).ToListAsync();
            Assert.Equal(new[] { first, second }.Order(), legacy.Select(row => row.ActaRegistralId).Order());
            Assert.All(legacy, row =>
            {
                Assert.Equal(expediente, row.ExpedienteId);
                Assert.Equal("REF-LEGADA", row.DocumentoFuenteRef);
                Assert.False(row.VisibleEnConsulta);
            });
            Assert.Null((await db.Expedientes.AsNoTracking().SingleAsync()).ActaRegistralId);
            Assert.Empty(await db.OriginalesDigitales.ToListAsync());
            await migrator.MigrateAsync(initial);
            Assert.Equal([initial], await db.Database.GetAppliedMigrationsAsync());
            await migrator.MigrateAsync(catalog);
            await migrator.MigrateAsync();

            var root = Path.Combine(Path.GetTempPath(), $"PartidasWeb-RegistryFiles-{Guid.NewGuid():N}");
            var originalTestRoot = root + "-versiones";
            try
            {
                var files = new PrivateRegistryFiles(new RegistryEnvironment(), new RegistryCatalogOptions { PrivateRoot = root });
                var distribution = Environment.GetEnvironmentVariable("PARTIDAS_REGISTRY_DEMO_PROFILE") switch
                {
                    null or "initial" => InitialDistribution,
                    "1000" => ExpandedDistribution,
                    _ => throw new InvalidOperationException("Perfil de fixture registral desconocido.")
                };
                await SeedDemoAsync(db, files, distribution);
                await SeedDemoAsync(db, files, distribution);
                var sample = await db.ActasRegistrales.AsNoTracking().Where(x => x.NumeroActa.StartsWith("DEMO-")).ToListAsync();
                var originals = await db.OriginalesDigitales.AsNoTracking().ToListAsync();
                Assert.Equal(distribution.Sum(x => x.Apt + x.Unfit + x.Physical), sample.Count);
                Assert.All(sample, row => Assert.Null(row.ExpedienteId));
                Assert.Equal(distribution.Sum(x => x.Apt + x.Unfit), originals.Count);
                Assert.Equal(originals.Count, Directory.GetFiles(root).Length);
                foreach (var (type, apt, unfit, physical) in distribution)
                {
                    var ids = sample.Where(x => x.TipoActa == type).Select(x => x.ActaRegistralId).ToHashSet();
                    var digital = originals.Where(x => ids.Contains(x.ActaRegistralId)).ToArray();
                    Assert.Equal(apt, digital.Count(x => x.Apto == true));
                    Assert.Equal(unfit, digital.Count(x => x.Apto == false));
                    Assert.Equal(physical, ids.Count - digital.Length);
                    output.WriteLine($"{type}: {apt} aptas, {unfit} no aptas, {physical} físicas.");
                }
                foreach (var original in originals)
                {
                    await using var pdf = await files.OpenVerifiedAsync(original.Referencia, original.Hash, original.Bytes, default);
                    using var reader = new StreamReader(pdf, Encoding.ASCII);
                    Assert.Contains("DOCUMENTO FICTICIO - SIN VALOR OFICIAL", await reader.ReadToEndAsync());
                }

                var acta = legacy[0];
                var originalTestFiles = new PrivateRegistryFiles(new RegistryEnvironment(),
                    new RegistryCatalogOptions { PrivateRoot = originalTestRoot });
                await ExerciseOriginalsAsync(options, originalTestFiles, acta.ActaRegistralId);
                db.Expedientes.AddRange(new Expediente { NumeroExpediente = "VINCULO-FUTURO-1", ActaRegistralId = acta.ActaRegistralId },
                    new Expediente { NumeroExpediente = "VINCULO-FUTURO-2", ActaRegistralId = acta.ActaRegistralId });
                await db.SaveChangesAsync();
                Assert.Equal(2, await db.Expedientes.CountAsync(x => x.ActaRegistralId == acta.ActaRegistralId));
                var aplicadas = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
                var down = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(initial));
                Assert.Equal(51061, down.Number);
                Assert.Equal(aplicadas, await db.Database.GetAppliedMigrationsAsync());
                Assert.Equal(identityHistory, await identity.Database.GetAppliedMigrationsAsync());
            }
            finally
            {
                foreach (var folder in new[] { root, originalTestRoot })
                {
                    if (!Directory.Exists(folder))
                        continue;
                    foreach (var file in Directory.EnumerateFiles(folder))
                        File.Delete(file);
                    Directory.Delete(folder);
                }
            }
        });

    private async Task WithDisposableDatabaseAsync(Func<string, Task> test)
    {
        const string server = @"(localdb)\MSSQLLocalDB";
        var name = $"PartidasWeb_RegistryTest_{Guid.NewGuid():N}";
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = "master",
            IntegratedSecurity = true,
            Encrypt = false,
            Pooling = false
        };
        await using var master = new SqlConnection(connection.ConnectionString);
        await master.OpenAsync();
        await using var check = master.CreateCommand();
        check.CommandText = "SELECT CAST(SERVERPROPERTY('IsLocalDB') AS int)";
        Assert.Equal(1, await check.ExecuteScalarAsync());

        await using var create = master.CreateCommand();
        create.CommandText = $"CREATE DATABASE [{name}]";
        await create.ExecuteNonQueryAsync();
        try
        {
            connection.InitialCatalog = name;
            await using (var target = new SqlConnection(connection.ConnectionString))
            {
                await target.OpenAsync();
                Assert.Equal(server, target.DataSource, ignoreCase: true);
                Assert.Equal(name, target.Database);
            }
            output.WriteLine($"Instancia LocalDB comprobada: {server}; catálogo nuevo: {name}");

            await test(connection.ConnectionString);
        }
        finally
        {
            // CREATE DATABASE succeeded in this test; no environment-provided catalog is used.
            await using var drop = master.CreateCommand();
            drop.CommandText = $"DROP DATABASE [{name}]";
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static ActaEditViewModel Form() => new()
    {
        TipoActa = TipoActa.Nacimiento, NumeroActa = "ABC", Anio = 2026, TitularPrincipal = "Registro ficticio"
    };

    private static readonly (TipoActa Type, int Apt, int Unfit, int Physical)[] InitialDistribution =
        [(TipoActa.Nacimiento, 65, 5, 24), (TipoActa.Matrimonio, 14, 1, 5), (TipoActa.Defuncion, 14, 1, 5)];
    private static readonly (TipoActa Type, int Apt, int Unfit, int Physical)[] ExpandedDistribution =
        [(TipoActa.Nacimiento, 490, 35, 175), (TipoActa.Matrimonio, 105, 8, 37), (TipoActa.Defuncion, 105, 7, 38)];
    private static readonly DateTimeOffset FixtureDate = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Guid StableId(string key) => new(SHA256.HashData(Encoding.ASCII.GetBytes("registry-v2:" + key)).AsSpan(0, 16));

    internal static byte[] DemoPdf(string number)
    {
        using var pdf = new MemoryStream();
        void Write(string text) => pdf.Write(Encoding.ASCII.GetBytes(text));
        var content = $"BT /F1 15 Tf 48 700 Td (DOCUMENTO FICTICIO - SIN VALOR OFICIAL) Tj 0 -30 Td ({number}) Tj ET\n";
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}endstream"
        };
        Write("%PDF-1.4\n");
        var offsets = new List<long>();
        foreach (var value in objects)
        {
            offsets.Add(pdf.Position);
            Write(FormattableString.Invariant($"{offsets.Count} 0 obj\n{value}\nendobj\n"));
        }
        var table = pdf.Position;
        Write("xref\n0 6\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            Write(FormattableString.Invariant($"{offset:D10} 00000 n \n"));
        Write(FormattableString.Invariant($"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{table}\n%%EOF\n"));
        return pdf.ToArray();
    }

    private static (TipoActa Type, bool? Apt, string Key)[] DemoRows(
        (TipoActa Type, int Apt, int Unfit, int Physical)[] distribution) =>
        distribution.SelectMany(group => new[] { (Kind: "A", Apt: (bool?)true, Count: group.Apt),
            (Kind: "N", Apt: (bool?)false, Count: group.Unfit), (Kind: "F", Apt: (bool?)null, Count: group.Physical) }
            .SelectMany(category => Enumerable.Range(1, category.Count).Select(index => (group.Type, category.Apt,
                FormattableString.Invariant($"DEMO-{(int)group.Type}-{category.Kind}-{index:D4}"))))).ToArray();

    [Fact]
    public void ExpandedProfileKeepsInitialKeysAndCategories()
    {
        var initial = DemoRows(InitialDistribution);
        var expanded = DemoRows(ExpandedDistribution).ToHashSet();
        Assert.Equal(134, initial.Length);
        Assert.Equal(93, initial.Count(row => row.Apt == true));
        Assert.Equal(7, initial.Count(row => row.Apt == false));
        Assert.Equal(34, initial.Count(row => row.Apt is null));
        Assert.Equal(1000, expanded.Count);
        Assert.Equal(750, expanded.Count(row => row.Apt.HasValue));
        Assert.All(initial, row => Assert.Contains(row, expanded));
    }

    private static async Task SeedDemoAsync(AuditoriaDbContext db, PrivateRegistryFiles files,
        (TipoActa Type, int Apt, int Unfit, int Physical)[] distribution)
    {
        var prior = await db.ActasRegistrales.AsNoTracking().Where(x => x.NumeroActa.Trim().StartsWith("DEMO-")).ToListAsync();
        var expected = DemoRows(distribution);
        var reserved = expected.ToDictionary(row => row.Key, row => StableId(row.Key), StringComparer.OrdinalIgnoreCase);
        Assert.All(prior, acta => Assert.True(reserved.TryGetValue(acta.NumeroActa, out var id) && acta.ActaRegistralId == id));
        var priorIds = prior.Select(x => x.ActaRegistralId).ToHashSet();
        var existing = await db.OriginalesDigitales.AsNoTracking()
            .Where(x => priorIds.Contains(x.ActaRegistralId)).ToDictionaryAsync(x => x.ActaRegistralId);
        foreach (var row in expected)
        {
            var id = reserved[row.Key];
            var digital = row.Apt.HasValue;
            if (priorIds.Contains(id))
            {
                Assert.Equal(digital, existing.TryGetValue(id, out var saved));
                if (saved is not null)
                {
                    Assert.Equal(row.Apt, saved.Apto);
                    Assert.Equal(Convert.ToHexString(SHA256.HashData(DemoPdf(row.Key))), saved.Hash);
                    await using var verified = await files.OpenVerifiedAsync(saved.Referencia, saved.Hash, saved.Bytes, default);
                }
                continue;
            }
            db.ActasRegistrales.Add(new ActaRegistral
            {
                ActaRegistralId = id, TipoActa = row.Type, NumeroActa = row.Key, Anio = 2000, FechaRegistroUtc = FixtureDate,
                TitularPrincipal = "Titular ficticio " + row.Key, VisibleEnConsulta = true
            });
            if (!digital)
                continue;
            var reference = StableId(row.Key + ":bytes");
            await using var pdf = new MemoryStream(DemoPdf(row.Key));
            var stored = await files.WriteAsync(reference, pdf, default);
            db.OriginalesDigitales.Add(new OriginalDigital
            {
                Id = StableId(row.Key + ":original"), ActaRegistralId = id, Version = 1, Referencia = reference,
                Hash = stored.Hash, Bytes = stored.Bytes, Origen = "Fixture ficticia", Estado = EstadoOriginal.Verificado,
                CargadoPor = "fixture", CargadoUtc = FixtureDate, VerificadoPor = "fixture", VerificadoUtc = FixtureDate,
                Apto = row.Apt, Vigente = true, Revision = StableId(row.Key + ":revision"),
                Motivo = row.Apt == false ? "Ejemplo ficticio no apto" : null
            });
        }
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private static async Task ExerciseOriginalsAsync(DbContextOptions<AuditoriaDbContext> options, PrivateRegistryFiles files, Guid acta)
    {
        await using var db = new AuditoriaDbContext(options);
        var station = new RegistryOriginals(db, files, TimeProvider.System);
        await using var firstPdf = new MemoryStream(DemoPdf("PRIMERA-VERSION"));
        Assert.Equal(OriginalResult.Success, await station.UploadAsync(acta, firstPdf, "Prueba", "actor", default));
        var first = await db.OriginalesDigitales.AsNoTracking().SingleAsync(x => x.ActaRegistralId == acta);
        Assert.Equal(OriginalResult.Success, await station.ReviewAsync(acta, first.Id, first.Revision,
            OriginalDecision.VerificarApto, null, "actor", default));
        var previous = await db.OriginalesDigitales.AsNoTracking().SingleAsync(x => x.ActaRegistralId == acta);
        Assert.Equal(OriginalResult.Invalid, await station.UploadAsync(acta, new MemoryStream("archivo inválido"u8.ToArray()), "Prueba", "actor", default));
        await using var pdf = new MemoryStream(DemoPdf("SEGUNDA-VERSION"));
        Assert.Equal(OriginalResult.Success, await station.UploadAsync(acta, pdf, "Prueba", "actor", default));
        var second = await db.OriginalesDigitales.AsNoTracking().SingleAsync(x => x.ActaRegistralId == acta && x.Version == 2);
        Assert.False(second.Vigente);
        Assert.Null(second.Apto);
        await using (var failing = new AuditoriaDbContext(new DbContextOptionsBuilder<AuditoriaDbContext>(options)
            .AddInterceptors(new FailPublication()).Options))
        {
            var failure = new RegistryOriginals(failing, files, TimeProvider.System);
            await Assert.ThrowsAsync<DbUpdateException>(() => failure.ReviewAsync(acta, second.Id, second.Revision,
                OriginalDecision.VerificarApto, null, "actor", default));
        }
        Assert.True((await db.OriginalesDigitales.AsNoTracking().SingleAsync(x => x.Id == previous.Id)).Vigente);
        async Task<OriginalResult> ReviewAsync()
        {
            await using var parallel = new AuditoriaDbContext(options);
            return await new RegistryOriginals(parallel, files, TimeProvider.System).ReviewAsync(acta, second.Id,
                second.Revision, OriginalDecision.VerificarNoApto, "Prueba", "actor", default);
        }
        var results = await Task.WhenAll(ReviewAsync(), ReviewAsync());
        Assert.Single(results, result => result == OriginalResult.Success);
        Assert.Single(results, result => result == OriginalResult.Conflict);
        var versions = await db.OriginalesDigitales.AsNoTracking().Where(x => x.ActaRegistralId == acta).ToListAsync();
        Assert.Equal(EstadoOriginal.Sustituido, versions.Single(x => x.Id == previous.Id).Estado);
        Assert.False(versions.Single(x => x.Vigente).Apto);
    }

    private sealed class FailPublication : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (data.Context!.ChangeTracker.Entries<OriginalDigital>().Any(entry =>
                entry.State == EntityState.Modified && entry.Entity.Vigente))
                throw new DbUpdateException("Fallo ficticio al publicar la versión.");
            return ValueTask.FromResult(result);
        }
    }

    private sealed class RegistryEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "PartidasWeb.Tests";
        public string EnvironmentName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public string WebRootPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static async Task<bool> InsertAsync(DbContextOptions<AuditoriaDbContext> options, string number)
    {
        await using var db = new AuditoriaDbContext(options);
        try
        {
            var form = Form();
            form.NumeroActa = number;
            form.DniTitularPrincipal = "80000101";
            await new MvcWorkflowServices(db).CreateActaAsync(form);
            return true;
        }
        catch (ActaDuplicadaException)
        {
            Assert.Empty(db.ChangeTracker.Entries());
            return false;
        }
    }

    private sealed class TwoSaves : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrivals;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var arrival = Interlocked.Increment(ref arrivals);
            if (arrival == 2)
                gate.TrySetResult();
            await gate.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }
    }

    private sealed class LocalDbFactAttribute : FactAttribute
    {
        public LocalDbFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("PARTIDAS_RUN_LOCALDB_REGISTRY_TEST") != "1")
                Skip = "Requiere autorización explícita para crear una base desechable en LocalDB.";
        }
    }
}
