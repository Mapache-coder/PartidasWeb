namespace PartidasWeb.Models;

public enum EstadoOrdenSatV2 { Pendiente, Incierta, Anulada, Pagada, ConciliacionExcepcional }
public enum AccionSatV2 { Cobrar, SimularSinCobroIncierto, SimularCobroIncierto, Conciliar, Anular, Vencer }

public sealed class OrdenSatV2
{
    public Guid Id { get; set; }
    public Guid ExpedienteId { get; set; }
    public SolicitudCiudadana Solicitud { get; set; } = null!;
    public Guid ClaveEmision { get; set; }
    public string Referencia { get; set; } = null!;
    public decimal Importe { get; set; }
    public string Moneda { get; set; } = null!;
    public DateTimeOffset EmitidaUtc { get; set; }
    public DateTimeOffset VenceUtc { get; set; }
    public EstadoOrdenSatV2 Estado { get; set; }
    public bool Vigente { get; set; } = true;
    public bool AusenciaAcreditada { get; set; }
    public CobroSatV2? Cobro { get; set; }
}

public sealed class CobroSatV2
{
    public Guid OrdenId { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid Referencia { get; set; }
    public DateTimeOffset FechaUtc { get; set; }
    public Guid Correlacion { get; set; }
}

internal sealed class EventoSatV2
{
    public Guid OrdenId { get; set; }
    public Guid Clave { get; set; }
    public AccionSatV2 Accion { get; set; }
    public string Resultado { get; set; } = null!;
    public DateTimeOffset FechaUtc { get; set; }
    public Guid Correlacion { get; set; }
}
