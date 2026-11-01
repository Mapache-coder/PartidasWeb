namespace PartidasWeb.Models;

public enum TipoActa
{
    Nacimiento,
    Matrimonio,
    Defuncion
}

public enum EstadoExpediente
{
    Borrador,
    PendientePago,
    EnRevision,
    Subsanacion,
    Firmado,
    Entregado
}

public enum EstadoPagoSat
{
    Creada,
    Pendiente,
    Confirmada,
    Rechazada,
    Conciliada
}

public enum EstadoOcr
{
    Pendiente,
    Procesado,
    Validado,
    Rechazado
}

public enum ResultadoAuditoria
{
    Exito,
    Rechazo,
    Error,
    Pendiente
}

public sealed class Expediente
{
    public Guid ExpedienteId { get; set; } = Guid.NewGuid();
    public string NumeroExpediente { get; set; } = string.Empty;
    public string CiudadanoId { get; set; } = string.Empty;
    public string? CorreoContacto { get; set; }
    public TipoActa TipoActa { get; set; }
    public EstadoExpediente Estado { get; set; } = EstadoExpediente.Borrador;
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset FechaActualizacionUtc { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<ActaRegistral> Actas { get; } = new List<ActaRegistral>();
    public ICollection<PagoSat> Pagos { get; } = new List<PagoSat>();
    public ICollection<AuditoriaLog> AuditoriaLogs { get; } = new List<AuditoriaLog>();
}

public sealed class ActaRegistral
{
    public Guid ActaRegistralId { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public TipoActa TipoActa { get; set; }
    public string NumeroActa { get; set; } = string.Empty;
    public short Anio { get; set; }
    public string TitularPrincipal { get; set; } = string.Empty;
    public string? TitularSecundario { get; set; }
    public string? DniTitularPrincipal { get; set; }
    public string? DniTitularSecundario { get; set; }
    public string DocumentoFuenteHash { get; set; } = string.Empty;
    public string DocumentoFuenteRef { get; set; } = string.Empty;
    public EstadoOcr? OcrEstado { get; set; }
    public decimal? OcrConfianza { get; set; }
    public string? OcrVersion { get; set; }
    public string? OcrValidadoPor { get; set; }
    public DateTimeOffset? OcrValidadoUtc { get; set; }
    public DateTimeOffset FechaRegistroUtc { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public Expediente Expediente { get; set; } = null!;
}

public sealed class PagoSat
{
    public Guid PagoSatId { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string OrdenSatRef { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public string Moneda { get; set; } = "PEN";
    public EstadoPagoSat Estado { get; set; } = EstadoPagoSat.Creada;
    public string? CodigoRespuesta { get; set; }
    public DateTimeOffset FechaOperacionUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FechaConciliacionUtc { get; set; }
    public string? RespuestaHash { get; set; }

    public Expediente Expediente { get; set; } = null!;
}

public sealed class AuditoriaLog
{
    public Guid AuditoriaLogId { get; set; } = Guid.NewGuid();
    public Guid? ExpedienteId { get; set; }
    public Guid CorrelationId { get; set; }
    public string? ActorId { get; set; }
    public string Operacion { get; set; } = string.Empty;
    public string Recurso { get; set; } = string.Empty;
    public ResultadoAuditoria Resultado { get; set; }
    public string? CodigoError { get; set; }
    public string? DetalleHash { get; set; }
    public DateTimeOffset FechaUtc { get; set; } = DateTimeOffset.UtcNow;

    public Expediente? Expediente { get; set; }
}
