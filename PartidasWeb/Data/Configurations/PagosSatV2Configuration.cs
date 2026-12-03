using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class OrdenSatV2Configuration : IEntityTypeConfiguration<OrdenSatV2>
{
    public void Configure(EntityTypeBuilder<OrdenSatV2> builder)
    {
        builder.ToTable("OrdenesSatV2", t =>
        {
            t.HasCheckConstraint("CK_OrdenSatV2_Tarifa", "[Importe] = 13.40 AND [Moneda] = 'PEN'");
            t.HasCheckConstraint("CK_OrdenSatV2_Vigente", "([Estado] = 'Anulada' AND [Vigente] = 0) OR ([Estado] <> 'Anulada' AND [Vigente] = 1)");
        });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.ExpedienteId });
        builder.HasIndex(x => x.Referencia).IsUnique();
        builder.HasIndex(x => new { x.ExpedienteId, x.ClaveEmision }).IsUnique();
        builder.HasIndex(x => x.ExpedienteId).IsUnique().HasFilter("[Vigente] = 1");
        builder.Property(x => x.Referencia).HasMaxLength(24).IsUnicode(false);
        builder.Property(x => x.Moneda).HasMaxLength(3);
        builder.Property(x => x.Importe).HasPrecision(9, 2);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(24);
        builder.HasOne(x => x.Solicitud).WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CobroSatV2Configuration : IEntityTypeConfiguration<CobroSatV2>
{
    public void Configure(EntityTypeBuilder<CobroSatV2> builder)
    {
        builder.ToTable("CobrosSatV2");
        builder.HasKey(x => x.OrdenId);
        builder.HasIndex(x => x.ExpedienteId).IsUnique();
        builder.HasIndex(x => x.Referencia).IsUnique();
        builder.HasOne<OrdenSatV2>().WithOne(x => x.Cobro)
            .HasForeignKey<CobroSatV2>(x => new { x.OrdenId, x.ExpedienteId })
            .HasPrincipalKey<OrdenSatV2>(x => new { x.Id, x.ExpedienteId }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EventoSatV2Configuration : IEntityTypeConfiguration<EventoSatV2>
{
    public void Configure(EntityTypeBuilder<EventoSatV2> builder)
    {
        builder.ToTable("EventosSatV2");
        builder.HasKey(x => new { x.OrdenId, x.Clave });
        builder.Property(x => x.Accion).HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.Resultado).HasMaxLength(36);
        builder.HasOne<OrdenSatV2>().WithMany().HasForeignKey(x => x.OrdenId).OnDelete(DeleteBehavior.Restrict);
    }
}
