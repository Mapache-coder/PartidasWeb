using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class SolicitudCiudadanaConfiguration : IEntityTypeConfiguration<SolicitudCiudadana>
{
    public void Configure(EntityTypeBuilder<SolicitudCiudadana> builder)
    {
        builder.ToTable("SolicitudesCiudadanas", table =>
        {
            table.HasCheckConstraint("CK_Solicitud_Copias", "[Copias] = 1");
            table.HasCheckConstraint("CK_Solicitud_Tarifa", "[Importe] = 13.40 AND [Moneda] = 'PEN'");
        });
        builder.HasKey(x => x.ExpedienteId);
        builder.Property(x => x.SolicitanteId).HasMaxLength(450);
        builder.Property(x => x.Importe).HasPrecision(9, 2);
        builder.Property(x => x.Moneda).HasMaxLength(3);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasOne(x => x.Expediente).WithOne(x => x.SolicitudCiudadana)
            .HasForeignKey<SolicitudCiudadana>(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ActaRegistral>().WithMany()
            .HasForeignKey(x => x.ActaRegistralId).OnDelete(DeleteBehavior.Restrict);
        builder.HasAlternateKey(x => new { x.ExpedienteId, x.SolicitanteId, x.ActaRegistralId });
        builder.HasIndex(x => new { x.SolicitanteId, x.ClaveIdempotencia }).IsUnique();
        builder.HasIndex(x => x.OrdenId).IsUnique();
    }
}

public sealed class CupoSolicitudConfiguration : IEntityTypeConfiguration<CupoSolicitud>
{
    public void Configure(EntityTypeBuilder<CupoSolicitud> builder)
    {
        builder.ToTable("CuposSolicitudes", table => table.HasCheckConstraint("CK_Cupo_Posicion", "[Posicion] BETWEEN 1 AND 3"));
        builder.HasKey(x => x.ExpedienteId);
        builder.Property(x => x.SolicitanteId).HasMaxLength(450);
        builder.HasIndex(x => new { x.SolicitanteId, x.Posicion }).IsUnique();
        builder.HasIndex(x => new { x.SolicitanteId, x.ActaRegistralId }).IsUnique();
        builder.HasOne<SolicitudCiudadana>().WithOne(x => x.Cupo)
            .HasPrincipalKey<SolicitudCiudadana>(x => new { x.ExpedienteId, x.SolicitanteId, x.ActaRegistralId })
            .HasForeignKey<CupoSolicitud>(x => new { x.ExpedienteId, x.SolicitanteId, x.ActaRegistralId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HechoSolicitudConfiguration : IEntityTypeConfiguration<HechoSolicitud>
{
    public void Configure(EntityTypeBuilder<HechoSolicitud> builder)
    {
        builder.ToTable("HechosSolicitudes");
        builder.HasKey(x => new { x.Tipo, x.Referencia });
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.Resultado).HasMaxLength(36);
        builder.Property(x => x.Importe).HasPrecision(9, 2);
        builder.Property(x => x.Moneda).HasMaxLength(3);
        builder.HasOne<SolicitudCiudadana>().WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
    }
}
