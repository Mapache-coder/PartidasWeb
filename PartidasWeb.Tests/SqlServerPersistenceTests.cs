using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class SqlServerPersistenceTests
{
    [Fact]
    public async Task Model_HasRequiredUniqueIndexesAndTables()
    {
        var connectionString = Environment.GetEnvironmentVariable("AUDITORIADB_TEST_CONNECTION")
            ?? $"Server=(localdb)\\MSSQLLocalDB;Integrated Security=True;Database=PartidasWeb_AuditoriaDB_Test_{Guid.NewGuid():N};TrustServerCertificate=True;Encrypt=False";
        var options = new DbContextOptionsBuilder<AuditoriaDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var db = new AuditoriaDbContext(options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        var model = db.Model;
        var acta = model.FindEntityType(typeof(PartidasWeb.Models.ActaRegistral))!;
        var index = acta.GetIndexes().Single(x => x.IsUnique && x.Properties.Select(p => p.Name).SequenceEqual(["TipoActa", "NumeroActa", "Anio"]));

        Assert.NotNull(index);
        Assert.NotNull(model.FindEntityType(typeof(PartidasWeb.Models.Expediente)));
        Assert.NotNull(model.FindEntityType(typeof(PartidasWeb.Models.PagoSat)));
        Assert.NotNull(model.FindEntityType(typeof(PartidasWeb.Models.AuditoriaLog)));

        await using var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM sys.indexes
            WHERE name = N'UX_ActasRegistrales_Tipo_Numero_Anio';
            """;
        var indexCount = (int)(await command.ExecuteScalarAsync() ?? 0);
        Assert.Equal(1, indexCount);

        await db.Database.EnsureDeletedAsync();
    }
}
