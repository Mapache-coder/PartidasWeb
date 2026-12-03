namespace PartidasWeb.Models;

public enum EstadoEmisionSimulada { Pendiente, Reservada, ArchivoVerificado, Publicada, Invalidada }

public sealed class EmisionSimulada
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public AtencionPagada Atencion { get; set; } = null!;
    public Guid RevisionPreparacion { get; set; }
    public Guid OriginalId { get; set; }
    public Guid RevisionOriginal { get; set; }
    public string FirmanteId { get; set; } = null!;
    public EstadoEmisionSimulada Estado { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public Guid? ClaveAprobacion { get; set; }
    public Guid? CorrelacionAprobacion { get; set; }
    public DateTimeOffset? AprobadaUtc { get; set; }
    public string? IdentidadFirmantePdf { get; set; }
    public Guid? ArchivoRef { get; set; }
    public string? HashFinal { get; set; }
    public long? Bytes { get; set; }
    public string CodigoPublico { get; set; } = null!;
    public string Modo { get; set; } = "SIMULADO";
    public DateTimeOffset? PublicadaUtc { get; set; }
}
