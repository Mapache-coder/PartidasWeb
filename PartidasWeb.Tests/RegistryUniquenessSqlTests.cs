using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;
using Xunit.Abstractions;

namespace PartidasWeb.Tests;

public sealed class RegistryUniquenessSqlTests(ITestOutputHelper output)
{
    [LocalDbFact]
    public async Task RegistryIndexArbitratesConcurrentInsertsWithoutPartialWrites()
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

            var options = new DbContextOptionsBuilder<AuditoriaDbContext>().UseSqlServer(connection.ConnectionString).Options;
            await using (var schema = new AuditoriaDbContext(options))
                await schema.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();

            var gate = new TwoSaves();
            var concurrent = new DbContextOptionsBuilder<AuditoriaDbContext>(options).AddInterceptors(gate).Options;
            var outcomes = await Task.WhenAll(InsertAsync(concurrent), InsertAsync(concurrent));
            Assert.Equal(1, outcomes.Count(success => success));

            await using var inspection = new AuditoriaDbContext(options);
            var acta = await inspection.ActasRegistrales.AsNoTracking().SingleAsync();
            var expediente = await inspection.Expedientes.AsNoTracking().SingleAsync();
            Assert.Equal(expediente.ExpedienteId, acta.ExpedienteId);
            Assert.Equal(8, acta.RowVersion.Length);

            var edit = Form();
            edit.ActaRegistralId = acta.ActaRegistralId;
            edit.TitularPrincipal = "Edición ficticia";
            Assert.True(await new MvcWorkflowServices(inspection).UpdateActaAsync(edit, acta.RowVersion));
            Assert.False(await new MvcWorkflowServices(inspection).UpdateActaAsync(edit, acta.RowVersion));

            var unrelated = new DbContextOptionsBuilder<AuditoriaDbContext>(options)
                .AddInterceptors(new DuplicateExpedienteNumber(expediente.NumeroExpediente)).Options;
            await using var failing = new AuditoriaDbContext(unrelated);
            var anotherKey = Form();
            anotherKey.NumeroActa = "2";
            var failure = await Assert.ThrowsAsync<DbUpdateException>(() =>
                new MvcWorkflowServices(failing).CreateActaAsync(anotherKey));
            Assert.Contains(Assert.IsType<SqlException>(failure.InnerException).Errors.Cast<SqlError>(),
                error => error.Number is 2601 or 2627);
            Assert.Empty(failing.ChangeTracker.Entries());
            Assert.Equal(1, await inspection.ActasRegistrales.CountAsync());
            Assert.Equal(1, await inspection.Expedientes.CountAsync());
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
        TipoActa = TipoActa.Nacimiento, NumeroActa = "1", Anio = 2026, TitularPrincipal = "Registro ficticio"
    };

    private static async Task<bool> InsertAsync(DbContextOptions<AuditoriaDbContext> options)
    {
        await using var db = new AuditoriaDbContext(options);
        try
        {
            await new MvcWorkflowServices(db).CreateActaAsync(Form());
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
            data.Context!.ChangeTracker.Entries<Expediente>().Single().Entity.NumeroExpediente = $"Fixture-{arrival}";
            if (arrival == 2)
                gate.TrySetResult();
            await gate.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }
    }

    private sealed class DuplicateExpedienteNumber(string number) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            data.Context!.ChangeTracker.Entries<Expediente>().Single().Entity.NumeroExpediente = number;
            return ValueTask.FromResult(result);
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
