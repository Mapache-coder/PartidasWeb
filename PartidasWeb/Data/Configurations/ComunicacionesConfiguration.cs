using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class AvisoTramiteConfiguration : IEntityTypeConfiguration<AvisoTramite>
{
    public void Configure(EntityTypeBuilder<AvisoTramite> b)
    {
        b.ToTable("AvisosTramite");
        b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Ambito).HasConversion<string>().HasMaxLength(24);
        b.Property(x => x.DestinatarioId).HasMaxLength(450);
        b.HasIndex(x => new { x.Tipo, x.HechoId, x.DestinatarioId, x.Ambito }).IsUnique();
        b.HasIndex(x => new { x.DestinatarioId, x.CreadoUtc });
        b.HasOne<Expediente>().WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CorreoTramiteConfiguration : IEntityTypeConfiguration<CorreoTramite>
{
    public void Configure(EntityTypeBuilder<CorreoTramite> b)
    {
        b.ToTable("CorreosTramite", table =>
        {
            table.HasCheckConstraint("CK_CorreoTramite_Intentos", "[Intentos] BETWEEN 0 AND 3");
            table.HasCheckConstraint("CK_CorreoTramite_Reserva", "([Estado] = 'EnCurso' AND [Reserva] IS NOT NULL AND [ReservaHastaUtc] IS NOT NULL) OR " +
                "([Estado] IN ('Pendiente','Aceptado','FalloDefinitivo','InciertoDefinitivo','SinDestinatario') AND [Reserva] IS NULL AND [ReservaHastaUtc] IS NULL)");
        });
        b.HasKey(x => x.AvisoId);
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(24);
        b.HasIndex(x => new { x.Estado, x.ProximoUtc });
        b.HasIndex(x => new { x.Estado, x.ReservaHastaUtc });
        b.HasOne(x => x.Aviso).WithOne().HasForeignKey<CorreoTramite>(x => x.AvisoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class HitoComunicacionConfiguration : IEntityTypeConfiguration<HitoComunicacion>
{
    public void Configure(EntityTypeBuilder<HitoComunicacion> b)
    {
        b.ToTable("HitosComunicacion");
        b.HasKey(x => new { x.ExpedienteId, x.Tipo });
        b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(32);
        b.HasOne<Expediente>().WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
    }
}
