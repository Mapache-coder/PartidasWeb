using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;

namespace PartidasWeb.Tests;

public sealed class PersistenceTestFixture : IDisposable
{
    private readonly string connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Integrated Security=True;Database=PartidasWeb_AuditoriaDB_Unit_{Guid.NewGuid():N};TrustServerCertificate=True;Encrypt=False";

    public PersistenceTestFixture()
    {
        using var db = CreateContext();
        db.Database.Migrate();
    }

    public AuditoriaDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AuditoriaDbContext>()
            .UseSqlServer(connectionString)
            .EnableDetailedErrors()
            .Options;
        return new AuditoriaDbContext(options);
    }

    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        db.AuditoriaLogs.RemoveRange(db.AuditoriaLogs);
        db.PagosSat.RemoveRange(db.PagosSat);
        db.ActasRegistrales.RemoveRange(db.ActasRegistrales);
        db.Expedientes.RemoveRange(db.Expedientes);
        await db.SaveChangesAsync();
    }

    public void Dispose()
    {
        using var db = CreateContext();
        db.Database.EnsureDeleted();
    }
}
