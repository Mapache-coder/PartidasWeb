using Microsoft.EntityFrameworkCore;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class SqlServerPersistenceTests
{
    [Fact]
    public async Task Model_HasRequiredUniqueIndexesAndTables()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();

        var model = db.Model;
        var acta = model.FindEntityType(typeof(PartidasWeb.Models.ActaRegistral))!;
        string[] columns = ["TipoActa", "NumeroActaNormalizado", "Anio"];
        const string indexName = "UX_ActasRegistrales_Tipo_Numero_Anio";
        var index = Assert.Single(acta.GetIndexes(), x => x.GetDatabaseName() == indexName);

        Assert.True(index.IsUnique);
        Assert.Null(index.GetFilter());
        Assert.Equal(columns, index.Properties.Select(p => p.Name));
        Assert.NotNull(acta.FindProperty(columns[1])!.GetComputedColumnSql());
        Assert.NotNull(model.FindEntityType(typeof(PartidasWeb.Models.Expediente)));
        Assert.NotNull(model.FindEntityType(typeof(PartidasWeb.Models.PagoSat)));
        Assert.NotNull(model.FindEntityType(typeof(PartidasWeb.Models.AuditoriaLog)));

        await using var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.name, COALESCE(cc.is_persisted, CONVERT(bit, 0))
            FROM sys.indexes AS i
            JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            LEFT JOIN sys.computed_columns AS cc ON cc.object_id = c.object_id AND cc.column_id = c.column_id
            WHERE i.object_id = OBJECT_ID(N'dbo.ActasRegistrales') AND i.name = @indexName
              AND i.is_unique = 1 AND i.has_filter = 0 AND i.is_disabled = 0 AND ic.key_ordinal > 0
            ORDER BY ic.key_ordinal;
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@indexName";
        parameter.Value = indexName;
        command.Parameters.Add(parameter);
        await using var reader = await command.ExecuteReaderAsync();
        var keys = new List<(string Name, bool ComputedAndPersisted)>();
        while (await reader.ReadAsync())
            keys.Add((reader.GetString(0), reader.GetBoolean(1)));
        Assert.Equal(columns, keys.Select(key => key.Name));
        Assert.Equal((columns[1], true), Assert.Single(keys, key => key.ComputedAndPersisted));
    }
}
