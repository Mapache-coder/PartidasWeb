using Microsoft.EntityFrameworkCore;
using PartidasWeb.Models;

namespace PartidasWeb.Data;

public sealed class AuditoriaDbContext(DbContextOptions<AuditoriaDbContext> options) : DbContext(options)
{
    public DbSet<Expediente> Expedientes => Set<Expediente>();
    public DbSet<ActaRegistral> ActasRegistrales => Set<ActaRegistral>();
    public DbSet<ParticipanteRegistral> ParticipantesRegistrales => Set<ParticipanteRegistral>();
    public DbSet<OriginalDigital> OriginalesDigitales => Set<OriginalDigital>();
    public DbSet<PagoSat> PagosSat => Set<PagoSat>();
    public DbSet<AuditoriaLog> AuditoriaLogs => Set<AuditoriaLog>();
    public DbSet<AvisoTramite> AvisosTramite => Set<AvisoTramite>();
    public DbSet<CorreoTramite> CorreosTramite => Set<CorreoTramite>();
    public DbSet<HitoComunicacion> HitosComunicacion => Set<HitoComunicacion>();
    public DbSet<SolicitudCiudadana> SolicitudesCiudadanas => Set<SolicitudCiudadana>();
    public DbSet<CupoSolicitud> CuposSolicitudes => Set<CupoSolicitud>();
    internal DbSet<HechoSolicitud> HechosSolicitudes => Set<HechoSolicitud>();
    public DbSet<OrdenSatV2> OrdenesSatV2 => Set<OrdenSatV2>();
    public DbSet<CobroSatV2> CobrosSatV2 => Set<CobroSatV2>();
    public DbSet<DevolucionSatV2> DevolucionesSatV2 => Set<DevolucionSatV2>();
    public DbSet<CodigoDevolucionSat> CodigosDevolucionSat => Set<CodigoDevolucionSat>();
    internal DbSet<EventoDevolucionSat> EventosDevolucionSat => Set<EventoDevolucionSat>();
    internal DbSet<EventoSatV2> EventosSatV2 => Set<EventoSatV2>();
    public DbSet<AtencionPagada> AtencionesPagadas => Set<AtencionPagada>();
    public DbSet<EmisionSimulada> EmisionesSimuladas => Set<EmisionSimulada>();
    public DbSet<DisponibilidadAtencion> DisponibilidadAtencion => Set<DisponibilidadAtencion>();
    public DbSet<HistorialAtencion> HistorialAtencion => Set<HistorialAtencion>();
    public DbSet<EvaluacionImposibilidadEmision> EvaluacionesImposibilidadEmision => Set<EvaluacionImposibilidadEmision>();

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
