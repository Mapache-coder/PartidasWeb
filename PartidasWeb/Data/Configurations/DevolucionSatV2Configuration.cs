using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class DevolucionSatV2Configuration : IEntityTypeConfiguration<DevolucionSatV2>
{
    public void Configure(EntityTypeBuilder<DevolucionSatV2> b)
    {
        b.ToTable("DevolucionesSatV2", t =>
        {
            t.HasCheckConstraint("CK_Devolucion_Cobro", "[TipoCobro] = 'PagoConfirmado' AND [Importe] > 0 AND [Moneda] = 'PEN'");
            t.HasCheckConstraint("CK_Devolucion_Estado", "[Estado] IN ('Evaluacion','Denegada','Autorizada','EnEjecucion','Completada') AND " +
                "(([Estado] IN ('Evaluacion','Denegada') AND [AutorizadorId] IS NULL) OR ([Estado] IN ('Autorizada','EnEjecucion','Completada') AND [AutorizadorId] IS NOT NULL)) AND " +
                "(([Estado] IN ('EnEjecucion','Completada') AND [EjecutorId] IS NOT NULL AND [ClaveEjecucion] IS NOT NULL AND [EjecutorId] <> [AutorizadorId]) OR " +
                "([Estado] NOT IN ('EnEjecucion','Completada') AND [EjecutorId] IS NULL AND [ClaveEjecucion] IS NULL)) AND " +
                "(([Estado] = 'Completada' AND [CompletadaUtc] IS NOT NULL) OR ([Estado] <> 'Completada' AND [CompletadaUtc] IS NULL))");
            t.HasCheckConstraint("CK_Devolucion_Evidencia", "LEN([Motivo]) > 0 AND LEN([Evidencia]) > 0");
            t.HasCheckConstraint("CK_Devolucion_MotivoControlado", "[MotivoControlado] IS NULL OR " +
                "([Excepcional] = 0 AND [MotivoControlado] IN (1,2,3,4)) OR ([Excepcional] = 1 AND [MotivoControlado] IN (5,6))");
        });
        b.HasIndex(x => x.CobroRef).IsUnique();
        b.Property(x => x.Importe).HasPrecision(9, 2);
        b.Property(x => x.Moneda).HasMaxLength(3);
        b.Property(x => x.TipoCobro).HasConversion<string>().HasMaxLength(24);
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.Property(x => x.Motivo).HasMaxLength(500);
        b.Property(x => x.Evidencia).HasMaxLength(1000);
        b.Property(x => x.AutorizadorId).HasMaxLength(450);
        b.Property(x => x.EjecutorId).HasMaxLength(450);
        b.HasOne(x => x.Solicitud).WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OrdenSatV2>().WithMany().HasForeignKey(x => new { x.OrdenId, x.ExpedienteId })
            .HasPrincipalKey(x => new { x.Id, x.ExpedienteId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<HechoSolicitud>().WithMany().HasForeignKey(x => new { x.TipoCobro, x.CobroRef }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CodigoDevolucionSatConfiguration : IEntityTypeConfiguration<CodigoDevolucionSat>
{
    public void Configure(EntityTypeBuilder<CodigoDevolucionSat> b)
    {
        b.ToTable("CodigosDevolucionSat");
        b.Property(x => x.Referencia).HasMaxLength(24).IsUnicode(false);
        b.HasIndex(x => x.Referencia).IsUnique();
        b.HasIndex(x => x.DevolucionId).IsUnique().HasFilter("[Vigente] = 1");
        b.HasOne<DevolucionSatV2>().WithMany(x => x.Codigos).HasForeignKey(x => x.DevolucionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EventoDevolucionSatConfiguration : IEntityTypeConfiguration<EventoDevolucionSat>
{
    public void Configure(EntityTypeBuilder<EventoDevolucionSat> b)
    {
        b.ToTable("EventosDevolucionSat");
        b.HasKey(x => new { x.DevolucionId, x.Clave });
        b.Property(x => x.ActorId).HasMaxLength(450);
        b.Property(x => x.Operacion).HasMaxLength(24);
        b.Property(x => x.Huella).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.Motivo).HasMaxLength(500);
        b.Property(x => x.Evidencia).HasMaxLength(1000);
        b.HasOne<DevolucionSatV2>().WithMany().HasForeignKey(x => x.DevolucionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CodigoDevolucionSat>().WithMany().HasForeignKey(x => x.CodigoId).OnDelete(DeleteBehavior.Restrict);
    }
}
