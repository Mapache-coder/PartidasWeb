using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

internal static class RegistroCivilConfigurationHelpers
{
    public static void ConfigureEnum<TEnum>(PropertyBuilder<TEnum> property)
        where TEnum : struct, Enum
    {
        property.HasConversion<string>().HasMaxLength(24);
    }

    public static void ConfigureNullableEnum<TEnum>(PropertyBuilder<TEnum?> property)
        where TEnum : struct, Enum
    {
        property.HasConversion<string>().HasMaxLength(24);
    }
}

public sealed class ExpedienteConfiguration : IEntityTypeConfiguration<Expediente>
{
    public void Configure(EntityTypeBuilder<Expediente> builder)
    {
        builder.ToTable("Expedientes");
        builder.HasKey(x => x.ExpedienteId);
        builder.Property(x => x.NumeroExpediente).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CiudadanoId).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CorreoContacto).HasMaxLength(254);
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.TipoActa));
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Estado));
        builder.Property(x => x.FechaCreacionUtc).IsRequired();
        builder.Property(x => x.FechaActualizacionUtc).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(x => x.NumeroExpediente).IsUnique();
    }
}

public sealed class ActaRegistralConfiguration : IEntityTypeConfiguration<ActaRegistral>
{
    public void Configure(EntityTypeBuilder<ActaRegistral> builder)
    {
        builder.ToTable("ActasRegistrales");
        builder.HasKey(x => x.ActaRegistralId);
        builder.Property(x => x.NumeroActa).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TitularPrincipal).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TitularSecundario).HasMaxLength(200);
        builder.Property(x => x.DniTitularPrincipal).HasMaxLength(20);
        builder.Property(x => x.DniTitularSecundario).HasMaxLength(20);
        builder.Property(x => x.DocumentoFuenteHash).HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(x => x.DocumentoFuenteRef).HasMaxLength(300).IsRequired();
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.TipoActa));
        RegistroCivilConfigurationHelpers.ConfigureNullableEnum(builder.Property(x => x.OcrEstado));
        builder.Property(x => x.OcrConfianza).HasPrecision(5, 4);
        builder.Property(x => x.OcrVersion).HasMaxLength(80);
        builder.Property(x => x.OcrValidadoPor).HasMaxLength(20);
        builder.Property(x => x.FechaRegistroUtc).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(x => new { x.TipoActa, x.NumeroActa, x.Anio })
            .IsUnique()
            .HasDatabaseName("UX_ActasRegistrales_Tipo_Numero_Anio");
        builder.HasIndex(x => new { x.DniTitularPrincipal, x.DniTitularSecundario });
        builder.HasOne(x => x.Expediente)
            .WithMany(x => x.Actas)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PagoSatConfiguration : IEntityTypeConfiguration<PagoSat>
{
    public void Configure(EntityTypeBuilder<PagoSat> builder)
    {
        builder.ToTable("PagosSat");
        builder.HasKey(x => x.PagoSatId);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(x => x.OrdenSatRef).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Importe).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.Moneda).HasMaxLength(3).IsFixedLength().IsRequired();
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Estado));
        builder.Property(x => x.CodigoRespuesta).HasMaxLength(40);
        builder.Property(x => x.RespuestaHash).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.FechaOperacionUtc).IsRequired();
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => new { x.ExpedienteId, x.OrdenSatRef });
        builder.HasOne(x => x.Expediente)
            .WithMany(x => x.Pagos)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditoriaLogConfiguration : IEntityTypeConfiguration<AuditoriaLog>
{
    public void Configure(EntityTypeBuilder<AuditoriaLog> builder)
    {
        builder.ToTable("AuditoriaLogs");
        builder.HasKey(x => x.AuditoriaLogId);
        builder.Property(x => x.ActorId).HasMaxLength(20);
        builder.Property(x => x.Operacion).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Recurso).HasMaxLength(120).IsRequired();
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Resultado));
        builder.Property(x => x.CodigoError).HasMaxLength(40);
        builder.Property(x => x.DetalleHash).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.FechaUtc).IsRequired();
        builder.HasIndex(x => x.CorrelationId);
        builder.HasIndex(x => new { x.ExpedienteId, x.FechaUtc });
        builder.HasOne(x => x.Expediente)
            .WithMany(x => x.AuditoriaLogs)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
