namespace PartidasWeb.Models;

public enum EstadoDevolucionSat { Evaluacion, Denegada, Autorizada, EnEjecucion, Completada }

public enum MotivoDevolucionSat
{
    DocumentoFisicoIrrecuperable = 1,
    DocumentoIlegibleNoSubsanable,
    InconsistenciaRegistralNoSubsanable,
    ImposibilidadDefinitivaEmision,
    CobroDuplicadoAcreditado,
    CobroTardioSolicitudCerrada
}

public static class MotivosDevolucionSat
{
    public static bool EsExcepcional(this MotivoDevolucionSat motivo) =>
        motivo is MotivoDevolucionSat.CobroDuplicadoAcreditado or MotivoDevolucionSat.CobroTardioSolicitudCerrada;

    public static string Nombre(this MotivoDevolucionSat motivo) => motivo switch
    {
        MotivoDevolucionSat.DocumentoFisicoIrrecuperable => "Documento físico irrecuperable",
        MotivoDevolucionSat.DocumentoIlegibleNoSubsanable => "Documento ilegible no subsanable",
        MotivoDevolucionSat.InconsistenciaRegistralNoSubsanable => "Inconsistencia registral no subsanable",
        MotivoDevolucionSat.ImposibilidadDefinitivaEmision => "Imposibilidad definitiva de emisión acreditada",
        MotivoDevolucionSat.CobroDuplicadoAcreditado => "Cobro duplicado acreditado",
        MotivoDevolucionSat.CobroTardioSolicitudCerrada => "Cobro tardío sobre solicitud cerrada",
        _ => throw new ArgumentOutOfRangeException(nameof(motivo))
    };
}

public sealed class DevolucionSatV2
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public SolicitudCiudadana Solicitud { get; set; } = null!;
    public Guid OrdenId { get; set; }
    public Guid CobroRef { get; set; }
    public TipoHechoSolicitud TipoCobro { get; set; } = TipoHechoSolicitud.PagoConfirmado;
    public bool Excepcional { get; set; }
    public decimal Importe { get; set; }
    public string Moneda { get; set; } = null!;
    public EstadoDevolucionSat Estado { get; set; }
    public Guid Revision { get; set; } = Guid.NewGuid();
    public string Motivo { get; set; } = null!;
    public MotivoDevolucionSat? MotivoControlado { get; set; }
    public string Evidencia { get; set; } = null!;
    public string? AutorizadorId { get; set; }
    public string? EjecutorId { get; set; }
    public Guid? ClaveEjecucion { get; set; }
    public DateTimeOffset? CompletadaUtc { get; set; }
    public ICollection<CodigoDevolucionSat> Codigos { get; set; } = [];
}

public sealed class CodigoDevolucionSat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DevolucionId { get; set; }
    public string Referencia { get; set; } = null!;
    public DateTimeOffset VenceUtc { get; set; }
    public bool Vigente { get; set; } = true;
}

internal sealed class EventoDevolucionSat
{
    public Guid DevolucionId { get; set; }
    public Guid Clave { get; set; }
    public string ActorId { get; set; } = null!;
    public string Operacion { get; set; } = null!;
    public string Huella { get; set; } = null!;
    public string? Motivo { get; set; }
    public string? Evidencia { get; set; }
    public Guid? CodigoId { get; set; }
    public Guid Correlacion { get; set; }
    public DateTimeOffset FechaUtc { get; set; }
}
