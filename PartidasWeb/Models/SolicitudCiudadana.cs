namespace PartidasWeb.Models;

public sealed class SolicitudCiudadana
{
    public Guid ExpedienteId { get; set; }
    public Expediente Expediente { get; set; } = null!;
    public string SolicitanteId { get; set; } = null!;
    public Guid ActaRegistralId { get; set; }
    public Guid ClaveIdempotencia { get; set; }
    public int Copias { get; set; }
    public decimal Importe { get; set; }
    public string Moneda { get; set; } = null!;
    public DateTimeOffset ReservaHastaUtc { get; set; }
    public Guid? OrdenId { get; set; }
    public bool PagoVirtual { get; set; }
    public bool PagoIncierto { get; set; }
    public bool ConciliacionExcepcional { get; set; }
    public DateTimeOffset? PagoConfirmadoUtc { get; set; }
    public DateTimeOffset? PlazoHastaUtc { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public CupoSolicitud? Cupo { get; set; }
}

public sealed class CupoSolicitud
{
    public Guid ExpedienteId { get; set; }
    public string SolicitanteId { get; set; } = null!;
    public Guid ActaRegistralId { get; set; }
    public int Posicion { get; set; }
}

public enum TipoHechoSolicitud
{
    OrdenAsociada, PagoIncierto, AusenciaDefinitiva, PagoConfirmado, Publicacion, DevolucionCompletada, OrdenAnulada, CancelacionCiudadana
}

internal sealed class HechoSolicitud
{
    public TipoHechoSolicitud Tipo { get; set; }
    public Guid Referencia { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid? OrdenId { get; set; }
    public DateTimeOffset OcurridoUtc { get; set; }
    public decimal? Importe { get; set; }
    public string? Moneda { get; set; }
    public Guid Correlacion { get; set; }
    public string Resultado { get; set; } = null!;
    public EstadoExpediente Estado { get; set; }
}
