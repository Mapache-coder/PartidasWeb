using Microsoft.EntityFrameworkCore;
using PartidasWeb.Models;

namespace PartidasWeb.Data;

public sealed class AuditoriaDbContext(DbContextOptions<AuditoriaDbContext> options) : DbContext(options)
{
    public DbSet<Expediente> Expedientes => Set<Expediente>();
    public DbSet<ActaRegistral> ActasRegistrales => Set<ActaRegistral>();
    public DbSet<OriginalDigital> OriginalesDigitales => Set<OriginalDigital>();
    public DbSet<PagoSat> PagosSat => Set<PagoSat>();
    public DbSet<AuditoriaLog> AuditoriaLogs => Set<AuditoriaLog>();
    public DbSet<SolicitudCiudadana> SolicitudesCiudadanas => Set<SolicitudCiudadana>();
    public DbSet<CupoSolicitud> CuposSolicitudes => Set<CupoSolicitud>();
    internal DbSet<HechoSolicitud> HechosSolicitudes => Set<HechoSolicitud>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditoriaDbContext).Assembly);
    }
}

public sealed class AuditoriaDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<AuditoriaDbContext>
{
    public AuditoriaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("AUDITORIADB_MIGRATION_CONNECTION")
            ?? "Server=(localdb)\\MSSQLLocalDB;Integrated Security=True;Database=PartidasWeb_AuditoriaDB_Design;TrustServerCertificate=True;Encrypt=False";
        var options = new DbContextOptionsBuilder<AuditoriaDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AuditoriaDbContext(options);
    }
}
