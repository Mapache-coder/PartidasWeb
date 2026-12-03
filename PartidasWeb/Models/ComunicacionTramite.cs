namespace PartidasWeb.Models;

public enum TipoAvisoTramite
{
    SolicitudRegistrada, PagoConfirmado, DocumentoDisponible, DevolucionAutorizada,
    DevolucionDenegada, DevolucionCompletada, Alerta24, Alerta36, Vencimiento48, FirmaSinRelevo, ColaSinTrabajador,
    EmisionFisicoIrrecuperable, EmisionIlegible, EmisionInconsistente, EmisionImposible
}

public enum EstadoCorreoTramite { Pendiente, EnCurso, Aceptado, FalloDefinitivo, InciertoDefinitivo, SinDestinatario }
public enum AmbitoAvisoTramite { Ciudadano, Responsable, Supervisor, HistoricoInstitucional }

public sealed class AvisoTramite
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExpedienteId { get; set; }
    public Guid HechoId { get; set; }
    public TipoAvisoTramite Tipo { get; set; }
    public AmbitoAvisoTramite Ambito { get; set; }
    public string DestinatarioId { get; set; } = null!;
    public DateTimeOffset CreadoUtc { get; set; }
    public DateTimeOffset? LeidoUtc { get; set; }
    public Guid Correlacion { get; set; }
}

public sealed class CorreoTramite
{
    public Guid AvisoId { get; set; }
    public AvisoTramite Aviso { get; set; } = null!;
    public EstadoCorreoTramite Estado { get; set; }
    public int Intentos { get; set; }
    public DateTimeOffset ProximoUtc { get; set; }
    public Guid? Reserva { get; set; }
    public DateTimeOffset? ReservaHastaUtc { get; set; }
}

public sealed class HitoComunicacion
{
    public Guid ExpedienteId { get; set; }
    public TipoAvisoTramite Tipo { get; set; }
    public DateTimeOffset RegistradoUtc { get; set; }
}
