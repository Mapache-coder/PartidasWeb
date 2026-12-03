namespace PartidasWeb.Models;

public enum EstadoAtencionPagada { Cola, Asignada, Preparada }

public sealed class AtencionPagada
{
    public Guid ExpedienteId { get; set; }
    public SolicitudCiudadana Solicitud { get; set; } = null!;
    public EstadoAtencionPagada Estado { get; set; }
    public string? TrabajadorId { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public Guid? OriginalPreparadoId { get; set; }
    public OriginalDigital? OriginalPreparado { get; set; }
}

public sealed class DisponibilidadAtencion
{
    public string TrabajadorId { get; set; } = null!;
    public bool Disponible { get; set; }
}

public sealed class HistorialAtencion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public string? TrabajadorId { get; set; }
    public string ActorId { get; set; } = null!;
    public string Operacion { get; set; } = null!;
    public string? Motivo { get; set; }
    public Guid Correlacion { get; set; }
    public DateTimeOffset FechaUtc { get; set; }
}
