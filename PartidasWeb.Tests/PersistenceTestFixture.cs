using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;

namespace PartidasWeb.Tests;

internal sealed class PersistenceTestFixture : IAsyncDisposable
{
    private readonly DbContextOptions<AuditoriaDbContext> options = new DbContextOptionsBuilder<AuditoriaDbContext>()
        .UseSqlServer($"Server=(localdb)\\MSSQLLocalDB;Integrated Security=True;Database=PartidasWeb_AuditoriaDB_Unit_{Guid.NewGuid():N};TrustServerCertificate=True;Encrypt=False;Pooling=False")
        .EnableDetailedErrors()
        .Options;

    private PersistenceTestFixture() { }

    public static async Task<PersistenceTestFixture> CreateAsync()
    {
        var fixture = new PersistenceTestFixture();
        try
        {
            await using var db = fixture.CreateContext();
            await db.Database.MigrateAsync();
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    public AuditoriaDbContext CreateContext() => new(options);

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }
}
