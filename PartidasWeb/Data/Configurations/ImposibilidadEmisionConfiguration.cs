using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class ImposibilidadEmisionConfiguration : IEntityTypeConfiguration<EvaluacionImposibilidadEmision>
{
    public void Configure(EntityTypeBuilder<EvaluacionImposibilidadEmision> b)
    {
        b.ToTable("EvaluacionesImposibilidadEmision", t =>
            t.HasCheckConstraint("CK_ImposibilidadEmision_Motivo", "[Motivo] IN (1,2,3,4)"));
        b.HasIndex(x => x.ExpedienteId).IsUnique().HasFilter("[Estado] IN (0,1)");
        b.HasOne<SolicitudCiudadana>().WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.ProponenteId).HasMaxLength(450);
        b.Property(x => x.EvaluadorId).HasMaxLength(450);
        b.Property(x => x.Evidencia).HasMaxLength(1000);
        b.Property(x => x.JustificacionDecision).HasMaxLength(500);
    }
}
