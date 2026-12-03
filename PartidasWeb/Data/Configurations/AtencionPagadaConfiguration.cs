using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class AtencionPagadaConfiguration : IEntityTypeConfiguration<AtencionPagada>
{
    public void Configure(EntityTypeBuilder<AtencionPagada> b)
    {
        b.ToTable("AtencionesPagadas", t => t.HasCheckConstraint("CK_Atencion_Recursos",
            "([Estado] = 'Cola' AND [TrabajadorId] IS NULL AND [OriginalPreparadoId] IS NULL) OR " +
            "([Estado] = 'Asignada' AND [TrabajadorId] IS NOT NULL AND [OriginalPreparadoId] IS NULL) OR " +
            "([Estado] = 'Preparada' AND [OriginalPreparadoId] IS NOT NULL)"));
        b.HasKey(x => x.ExpedienteId);
        b.HasOne(x => x.Solicitud).WithOne().HasForeignKey<AtencionPagada>(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.OriginalPreparado).WithMany().HasForeignKey(x => x.OriginalPreparadoId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.TrabajadorId).HasMaxLength(450);
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => new { x.Estado, x.TrabajadorId });
    }
}

public sealed class DisponibilidadAtencionConfiguration : IEntityTypeConfiguration<DisponibilidadAtencion>
{
    public void Configure(EntityTypeBuilder<DisponibilidadAtencion> b)
    {
        b.ToTable("DisponibilidadAtencion");
        b.HasKey(x => x.TrabajadorId);
        b.Property(x => x.TrabajadorId).HasMaxLength(450);
    }
}

public sealed class HistorialAtencionConfiguration : IEntityTypeConfiguration<HistorialAtencion>
{
    public void Configure(EntityTypeBuilder<HistorialAtencion> b)
    {
        b.ToTable("HistorialAtencion");
        b.HasKey(x => x.Id);
        b.HasOne<AtencionPagada>().WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ExpedienteId, x.FechaUtc });
        b.Property(x => x.TrabajadorId).HasMaxLength(450);
        b.Property(x => x.ActorId).HasMaxLength(450);
        b.Property(x => x.Operacion).HasMaxLength(30);
        b.Property(x => x.Motivo).HasMaxLength(500);
    }
}
