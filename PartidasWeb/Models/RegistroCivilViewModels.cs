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
