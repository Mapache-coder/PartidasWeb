namespace PartidasWeb.Models;

public enum EstadoImposibilidadEmision { Pendiente, Confirmada, Denegada }

public sealed class EvaluacionImposibilidadEmision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public Guid RevisionAtencion { get; set; }
    public required string ProponenteId { get; set; }
    public MotivoDevolucionSat Motivo { get; set; }
    public required string Evidencia { get; set; }
    public DateTimeOffset PropuestaUtc { get; set; }
    public EstadoImposibilidadEmision Estado { get; set; }
    public string? EvaluadorId { get; set; }
    public string? JustificacionDecision { get; set; }
    public DateTimeOffset? DecisionUtc { get; set; }
}
