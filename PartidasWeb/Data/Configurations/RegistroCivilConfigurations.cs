using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Data.Migrations;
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
        builder.Property(x => x.CiudadanoId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.CorreoContacto).HasMaxLength(254);
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.TipoActa));
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Estado));
        builder.Property(x => x.FechaCreacionUtc).IsRequired();
        builder.Property(x => x.FechaActualizacionUtc).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(x => x.NumeroExpediente).IsUnique();
        builder.HasOne(x => x.ActaRegistral).WithMany()
            .HasForeignKey(x => x.ActaRegistralId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ActaRegistralConfiguration : IEntityTypeConfiguration<ActaRegistral>
{
    public void Configure(EntityTypeBuilder<ActaRegistral> builder)
    {
        builder.ToTable("ActasRegistrales", t =>
            t.HasCheckConstraint("CK_Acta_AnioHecho", "[AnioHecho] IS NULL OR [AnioHecho] BETWEEN 1 AND [Anio]"));
        builder.HasKey(x => x.ActaRegistralId);
        builder.Property(x => x.NumeroActa).HasMaxLength(40).IsRequired();
        builder.Property(x => x.MotivoSuspension).HasMaxLength(500);
        builder.Property(x => x.TitularPrincipal).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TitularSecundario).HasMaxLength(200);
        builder.Property(x => x.DniTitularPrincipal).HasMaxLength(20);
        builder.Property(x => x.DniTitularSecundario).HasMaxLength(20);
        builder.Property(x => x.DocumentoFuenteHash).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.DocumentoFuenteRef).HasMaxLength(300);
        builder.Property<string>("NumeroActaNormalizado").HasMaxLength(40)
            .HasComputedColumnSql(RegistryCatalogV2.NormalizedActNumberSql, stored: true);
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.TipoActa));
        RegistroCivilConfigurationHelpers.ConfigureNullableEnum(builder.Property(x => x.OcrEstado));
        builder.Property(x => x.OcrConfianza).HasPrecision(5, 4);
        builder.Property(x => x.OcrVersion).HasMaxLength(80);
        builder.Property(x => x.OcrValidadoPor).HasMaxLength(20);
        builder.Property(x => x.FechaRegistroUtc).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(nameof(ActaRegistral.TipoActa), "NumeroActaNormalizado", nameof(ActaRegistral.Anio))
            .IsUnique()
            .HasFilter(null)
            .HasDatabaseName("UX_ActasRegistrales_Tipo_Numero_Anio");
        builder.HasIndex(x => new { x.DniTitularPrincipal, x.DniTitularSecundario });
        builder.HasIndex(x => new { x.TipoActa, x.AnioHecho });
        builder.HasOne(x => x.Expediente)
            .WithMany(x => x.Actas)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ParticipanteRegistralConfiguration : IEntityTypeConfiguration<ParticipanteRegistral>
{
    public void Configure(EntityTypeBuilder<ParticipanteRegistral> builder)
    {
        builder.ToTable("ParticipantesRegistrales", t =>
            t.HasCheckConstraint("CK_Participante_Posicion", "[Posicion] IN (1, 2) AND [Revision] > 0"));
        builder.HasKey(x => new { x.ActaRegistralId, x.Posicion, x.Revision });
        builder.Property(x => x.NombreHistorico).HasMaxLength(200);
        builder.Property(x => x.Dni).HasMaxLength(20);
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Rol));
        builder.HasIndex(x => new { x.Dni, x.ActaRegistralId });
        builder.HasOne(x => x.Persona).WithMany().HasForeignKey(x => x.PersonaRegistralId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ActaRegistral>().WithMany(x => x.Participantes).HasForeignKey(x => x.ActaRegistralId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PersonaRegistralConfiguration : IEntityTypeConfiguration<PersonaRegistral>
{
    public void Configure(EntityTypeBuilder<PersonaRegistral> builder) => builder.ToTable("PersonasRegistrales");
}

public sealed class OriginalDigitalConfiguration : IEntityTypeConfiguration<OriginalDigital>
{
    public void Configure(EntityTypeBuilder<OriginalDigital> builder)
    {
        builder.ToTable("OriginalesDigitales");
        builder.HasKey(x => x.Id);
        builder.HasOne<ActaRegistral>().WithMany().HasForeignKey(x => x.ActaRegistralId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ActaRegistralId, x.Version }).IsUnique();
        builder.HasIndex(x => x.ActaRegistralId).IsUnique().HasFilter("[Vigente] = 1");
        builder.HasIndex(x => x.Referencia).IsUnique();
        builder.Property(x => x.Hash).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.Origen).HasMaxLength(100);
        builder.Property(x => x.CargadoPor).HasMaxLength(450);
        builder.Property(x => x.VerificadoPor).HasMaxLength(450);
        builder.Property(x => x.Motivo).HasMaxLength(500);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Estado));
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
        builder.ToTable("AuditoriaLogs", table => table.UseSqlOutputClause(false));
        builder.HasKey(x => x.AuditoriaLogId);
        builder.Property(x => x.ActorId).HasMaxLength(20);
        builder.Property(x => x.Operacion).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Recurso).HasMaxLength(120).IsRequired();
        RegistroCivilConfigurationHelpers.ConfigureEnum(builder.Property(x => x.Resultado));
        builder.Property(x => x.CodigoError).HasMaxLength(40);
        builder.Property(x => x.DetalleHash).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.FechaUtc).IsRequired();
        builder.HasIndex(x => x.CorrelationId);
        builder.HasIndex(x => new { x.FechaUtc, x.AuditoriaLogId });
        builder.HasIndex(x => new { x.ExpedienteId, x.FechaUtc });
        builder.HasOne(x => x.Expediente)
            .WithMany(x => x.AuditoriaLogs)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
