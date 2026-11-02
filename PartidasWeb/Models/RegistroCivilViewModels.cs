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
    public IReadOnlyCollection<ActaSearchResultViewModel> Results { get; set; } = [];
}

public sealed record ActaSearchResultViewModel(Guid ActaRegistralId, TipoActa TipoActa, string NumeroActa, short Anio, string TitularPrincipal);

public sealed class CreateExpedienteViewModel
{
    [Required, Display(Name = "Tipo de acta")]
    public TipoActa? TipoActa { get; set; }
    [Required, StringLength(20), Display(Name = "DNI o CE")]
    public string CiudadanoId { get; set; } = string.Empty;
    [EmailAddress, StringLength(254), Display(Name = "Correo de contacto")]
    public string? CorreoContacto { get; set; }
    [Required, StringLength(40), Display(Name = "Número de acta")]
    public string NumeroActa { get; set; } = string.Empty;
    [Range(1900, 9999), Display(Name = "Año")]
    public short Anio { get; set; }
}

public sealed record ExpedienteSummaryViewModel(Guid ExpedienteId, string NumeroExpediente, TipoActa TipoActa, EstadoExpediente Estado, DateTimeOffset FechaActualizacionUtc);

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

public sealed class PublicValidationViewModel
{
    public Guid? ExpedienteId { get; set; }
    public string? NumeroExpediente { get; init; }
    public string? NumeroActa { get; init; }
    public TipoActa? TipoActa { get; init; }
    public short? Anio { get; init; }
    public string? TitularPrincipal { get; init; }
    public bool FirmaValida { get; init; }
    public bool Encontrado { get; init; }
    public bool IsInternalReview { get; set; }
    public string? Decision { get; set; }
    public string? Observacion { get; set; }
}

public sealed record ActaListItemViewModel(
    Guid ActaRegistralId,
    Guid ExpedienteId,
    TipoActa TipoActa,
    string NumeroActa,
    short Anio,
    string TitularPrincipal,
    EstadoExpediente Estado);

public sealed class ActaListViewModel
{
    public TipoActa? TipoActa { get; set; }
    public EstadoExpediente? Estado { get; set; }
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
}

public sealed class ActaDetailsViewModel : ActaEditViewModel
{
    public Guid ExpedienteId { get; init; }
    public EstadoExpediente Estado { get; init; }
    public DateTimeOffset FechaRegistroUtc { get; init; }
    public bool CanEdit { get; init; }
}
