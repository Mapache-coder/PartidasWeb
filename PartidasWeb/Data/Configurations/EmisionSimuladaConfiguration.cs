using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartidasWeb.Models;

namespace PartidasWeb.Data.Configurations;

public sealed class EmisionSimuladaConfiguration : IEntityTypeConfiguration<EmisionSimulada>
{
    public void Configure(EntityTypeBuilder<EmisionSimulada> b)
    {
        b.ToTable("EmisionesSimuladas", t =>
        {
            t.HasCheckConstraint("CK_Emision_Modo", "[Modo] = 'SIMULADO'");
            t.HasCheckConstraint("CK_Emision_Archivo", "[Estado] NOT IN ('ArchivoVerificado', 'Publicada') OR " +
                "([ArchivoRef] IS NOT NULL AND [HashFinal] IS NOT NULL AND [Bytes] IS NOT NULL AND [Bytes] > 0)");
            t.HasCheckConstraint("CK_Emision_Publicada", "[Estado] <> 'Publicada' OR " +
                "([PublicadaUtc] IS NOT NULL AND [AprobadaUtc] IS NOT NULL AND [ClaveAprobacion] IS NOT NULL AND [CorrelacionAprobacion] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Atencion).WithMany().HasForeignKey(x => x.ExpedienteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OriginalDigital>().WithMany().HasForeignKey(x => x.OriginalId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ExpedienteId, x.RevisionPreparacion }).IsUnique();
        b.HasIndex(x => x.ExpedienteId).IsUnique().HasFilter("[Estado] = 'Publicada'");
        b.HasIndex(x => x.CodigoPublico).IsUnique();
        b.HasIndex(x => x.ArchivoRef).IsUnique();
        b.HasIndex(x => new { x.FirmanteId, x.ClaveAprobacion }).IsUnique().HasFilter("[ClaveAprobacion] IS NOT NULL");
        b.Property(x => x.FirmanteId).HasMaxLength(450);
        b.Property(x => x.IdentidadFirmantePdf).HasMaxLength(200);
        b.Property(x => x.CodigoPublico).HasMaxLength(32).IsUnicode(false);
        b.Property(x => x.HashFinal).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.Modo).HasMaxLength(12);
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(24);
        b.Property(x => x.Revision).IsConcurrencyToken();
    }
}
