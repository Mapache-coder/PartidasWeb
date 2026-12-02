using System.ComponentModel.DataAnnotations;

namespace PartidasWeb.Models;

public sealed class ActaSearchViewModel
{
    [Required, Display(Name = "Tipo de acta")]
    public TipoActa? TipoActa { get; set; }
    [Required, StringLength(40), Display(Name = "Número de acta")]
    public string NumeroActa { get; set; } = string.Empty;
    [Range(1900, 9999), Display(Name = "Año")]
    public short Anio { get; set; }
    public bool? Exists { get; set; }
}

public sealed record ConfirmarSolicitudViewModel(Guid ActaId, Guid Clave, bool Confirmada);

public sealed record ResumenActaSolicitable(Guid Id, TipoActa Tipo, string Numero, short Anio);

public sealed record FormularioSolicitudViewModel(ActaSearchViewModel Busqueda, ResumenActaSolicitable? Acta = null,
    Guid? Clave = null);

public sealed record ExpedienteSummaryViewModel(Guid ExpedienteId, string NumeroExpediente, TipoActa TipoActa,
    EstadoExpediente Estado, DateTimeOffset FechaActualizacionUtc, DateTimeOffset? ReservaHastaUtc = null,
    DateTimeOffset? PlazoHastaUtc = null, decimal? Importe = null, string? Moneda = null,
    bool EnConciliacion = false);

public sealed record HitoSolicitudViewModel(EstadoExpediente Estado, DateTimeOffset FechaUtc, bool EnConciliacion = false);

public sealed record SeguimientoSolicitudViewModel(IReadOnlyList<ExpedienteSummaryViewModel> Expedientes,
    IReadOnlyList<HitoSolicitudViewModel> Historial);

public sealed class SubsanacionViewModel
{
    [Required]
    public Guid ExpedienteId { get; set; }
    [Required, StringLength(1000), Display(Name = "Respuesta")]
    public string Respuesta { get; set; } = string.Empty;
}

public sealed class OperatorDecisionViewModel
{
    [Required]
    public Guid ExpedienteId { get; set; }
    [Required, StringLength(1000), Display(Name = "Observación")]
    public string? Observacion { get; set; }
    [Required, Display(Name = "Decisión")]
    public string Decision { get; set; } = string.Empty;
}

public sealed record OperatorInboxItemViewModel(Guid ExpedienteId, string NumeroExpediente, TipoActa TipoActa, EstadoExpediente Estado, DateTimeOffset FechaActualizacionUtc);

public sealed class HomeDashboardViewModel
{
    public int ExpedientesEnRevision { get; init; }
    public int ActasRegistradas { get; init; }
    public int SolicitudesAtendidas { get; init; }
    public int AlertasPendientes { get; init; }
    public bool IsOperator { get; init; }
    public bool CanReadReports { get; init; }
}

public sealed class InboxFilterViewModel
{
    public string? Search { get; set; }
    public EstadoExpediente? Estado { get; set; }
    [DataType(DataType.Date)]
    public DateTime? Desde { get; set; }
    [DataType(DataType.Date)]
    public DateTime? Hasta { get; set; }
    public IReadOnlyCollection<OperatorInboxItemViewModel> Items { get; set; } = [];
}

public sealed record ActaComparisonViewModel(
    Guid ActaRegistralId,
    string Origen,
    TipoActa TipoActa,
    string NumeroActa,
    short Anio,
    string TitularPrincipal,
    string? TitularSecundario,
    string? DniTitularPrincipal,
    string? DniTitularSecundario);

public sealed class DuplicateReviewViewModel
{
    public Guid ExpedienteId { get; init; }
    public IReadOnlyCollection<ActaComparisonViewModel> Matches { get; init; } = [];
    public string? Decision { get; set; }
}

public sealed class OcrReviewViewModel
{
    public Guid ExpedienteId { get; init; }
    public string? PreviewUrl { get; init; }
    public string? SupportImageUrl { get; init; }
    public EstadoOcr Estado { get; init; }
    public decimal? Confianza { get; init; }
    public string? Version { get; init; }
    public string? Error { get; init; }
    public Dictionary<string, string?> Fields { get; init; } = [];
}

public sealed class OperatorObservationViewModel
{
    [Required]
    public Guid ExpedienteId { get; set; }
    [Required, StringLength(1000), Display(Name = "Observación")]
    public string Observacion { get; set; } = string.Empty;
    [Required, DataType(DataType.Date), Display(Name = "Plazo de subsanación")]
    public DateTime? FechaLimite { get; set; }
    [StringLength(1000), Display(Name = "Nota operativa")]
    public string? NotaOperativa { get; set; }
}

public sealed class ReportsViewModel
{
    public int TotalExpedientes { get; init; }
    public int Pendientes { get; init; }
    public int EnRevision { get; init; }
    public int Observados { get; init; }
    public int Aprobados { get; init; }
    public bool HasData => TotalExpedientes > 0;
}

public sealed record ActaListItemViewModel(
    Guid ActaRegistralId,
    TipoActa TipoActa,
    string NumeroActa,
    short Anio,
    string TitularPrincipal,
    EstadoExpediente? Estado);

public sealed class ActaListViewModel
{
    public TipoActa? TipoActa { get; set; }
    public EstadoExpediente? Estado { get; set; }
    public bool CanEdit { get; init; }
    public IReadOnlyCollection<ActaListItemViewModel> Items { get; init; } = [];
}

public class ActaEditViewModel
{
    public Guid? ActaRegistralId { get; set; }
    [Required, Display(Name = "Tipo de acta")]
    public TipoActa TipoActa { get; set; }
    [Required, StringLength(40), Display(Name = "Número de acta")]
    public string NumeroActa { get; set; } = string.Empty;
    [Range(1900, 9999), Display(Name = "Año")]
    public short Anio { get; set; }
    [Required, StringLength(200), Display(Name = "Titular principal")]
    public string TitularPrincipal { get; set; } = string.Empty;
    [StringLength(200), Display(Name = "Titular secundario")]
    public string? TitularSecundario { get; set; }
    [StringLength(20), Display(Name = "DNI del titular principal")]
    public string? DniTitularPrincipal { get; set; }
    [StringLength(20), Display(Name = "DNI del titular secundario")]
    public string? DniTitularSecundario { get; set; }
    public string? RowVersion { get; set; }
    [Display(Name = "Visible en la consulta pública")]
    public bool VisibleEnConsulta { get; set; }
}

public sealed class ActaDetailsViewModel : ActaEditViewModel
{
    public Guid? ExpedienteId { get; init; }
    public EstadoExpediente? Estado { get; init; }
    public DateTimeOffset FechaRegistroUtc { get; init; }
    public bool CanEdit { get; init; }
}

public sealed record OriginalListItem(Guid Id, int Version, EstadoOriginal Estado, bool? Apto, bool Vigente, Guid Revision);
public sealed record RegistryOriginalsViewModel(Guid ActaId, bool CanUpload, bool CanReview, IReadOnlyList<OriginalListItem> Items);
