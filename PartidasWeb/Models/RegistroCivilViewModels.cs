using System.ComponentModel.DataAnnotations;

namespace PartidasWeb.Models;

public sealed class InicioConsultaPartidaViewModel
{
    [Required, Display(Name = "Tipo de partida")]
    public TipoActa? Tipo { get; set; }

    [Required, StringLength(8), Display(Name = "DNI")]
    public string? Dni { get; set; }
    public bool DesdeInicio { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public bool? Encontrada { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string? Continuacion { get; set; }
}

public sealed class ActaSearchViewModel
{
    [Required(ErrorMessage = "Selecciona el tipo de partida."), Display(Name = "Tipo de acta")]
    public TipoActa? TipoActa { get; set; }
    [Required(ErrorMessage = "Ingresa el número de acta."), StringLength(40), Display(Name = "Número de acta")]
    public string NumeroActa { get; set; } = string.Empty;
    [Required(ErrorMessage = "Ingresa el año."), Range(1, 9999, ErrorMessage = "Ingresa un año válido."), Display(Name = "Año")]
    public short? Anio { get; set; }
    public CriterioAnioPublico Criterio { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public ResultadoConsultaPublica? Resultado { get; set; }
}

public enum CriterioAnioPublico
{
    [Display(Name = "Año de inscripción")] Inscripcion,
    [Display(Name = "Año del hecho")] Hecho
}

public enum ResultadoConsultaPublica { SinCoincidencia, Coincidencia, Ambigua }

public sealed record ConfirmarSolicitudViewModel(Guid ActaId, Guid Clave, bool Confirmada, string? Seleccion);

public sealed record ResumenActaSolicitable(Guid Id, TipoActa Tipo, string Numero, short Anio, short? AnioHecho,
    string Principal, string? Segundo, byte[] Version);

public sealed record FormularioSolicitudViewModel(ResumenActaSolicitable? Acta = null, Guid? Clave = null, string? Seleccion = null);

public sealed record ExpedienteSummaryViewModel(Guid ExpedienteId, string NumeroExpediente, TipoActa TipoActa,
    EstadoExpediente Estado, DateTimeOffset FechaActualizacionUtc, DateTimeOffset? ReservaHastaUtc = null,
    DateTimeOffset? PlazoHastaUtc = null, decimal? Importe = null, string? Moneda = null,
    bool EnConciliacion = false, string? Titulares = null, Guid? Revision = null, bool CupoOcupado = false,
    bool ObligacionFinancieraPendiente = false, DateTimeOffset? CierreConfirmadoUtc = null, DateTimeOffset? PublicadaUtc = null,
    bool TieneDevolucion = false)
{
    internal static readonly EstadoExpediente[] EstadosActivos =
    [
        EstadoExpediente.PendientePago, EstadoExpediente.Pagada, EstadoExpediente.EnRevision,
        EstadoExpediente.Subsanacion, EstadoExpediente.Firmado, EstadoExpediente.ColaTrabajador,
        EstadoExpediente.Preparacion, EstadoExpediente.EnDevolucion
    ];

    public bool MostrarPlazoEmision => PlazoHastaUtc.HasValue && Estado is not
        (EstadoExpediente.CerradaSinPago or EstadoExpediente.Entregado or EstadoExpediente.NoEmitible or
         EstadoExpediente.EnDevolucion or EstadoExpediente.Devuelta);

    public bool PuedeSolicitarCancelacion => Estado == EstadoExpediente.PendientePago && CupoOcupado &&
        !ObligacionFinancieraPendiente && !EnConciliacion && Revision.HasValue;

    public bool Coincide(FiltroSeguimiento filtro, DateTimeOffset ahoraUtc)
    {
        var grupo = Grupo(ahoraUtc);
        return filtro switch
        {
            FiltroSeguimiento.Vigentes => grupo != FiltroSeguimiento.Archivadas,
            FiltroSeguimiento.Entregadas => Estado == EstadoExpediente.Entregado,
            FiltroSeguimiento.Finalizadas => grupo != FiltroSeguimiento.Activas &&
                Estado is EstadoExpediente.CerradaSinPago or EstadoExpediente.Entregado or EstadoExpediente.Devuelta or EstadoExpediente.NoEmitible,
            _ => grupo == filtro
        };
    }

    public FiltroSeguimiento Grupo(DateTimeOffset ahoraUtc)
    {
        if (CupoOcupado || ObligacionFinancieraPendiente || EnConciliacion || EstadosActivos.Contains(Estado))
            return FiltroSeguimiento.Activas;
        return Estado switch
        {
            EstadoExpediente.CerradaSinPago when CierreConfirmadoUtc is { } cierre && cierre <= ahoraUtc.AddHours(-24)
                => FiltroSeguimiento.Archivadas,
            EstadoExpediente.Entregado when PublicadaUtc is { } publicacion && publicacion <= ahoraUtc.AddDays(-90)
                => FiltroSeguimiento.Archivadas,
            _ => FiltroSeguimiento.Recientes
        };
    }
}

public enum FiltroSeguimiento { Vigentes, Activas, Recientes, Archivadas, Entregadas, Finalizadas }

public enum HitoComplementario { ImposibilidadConfirmada, DevolucionAutorizada }

public sealed record HitoSolicitudViewModel(EstadoExpediente Estado, DateTimeOffset FechaUtc,
    bool EnConciliacion = false, TipoHechoSolicitud? Tipo = null, HitoComplementario? Complemento = null)
{
    public int OrdenEnEmpate => (Tipo, Complemento) switch
    {
        (null, null) => 0,
        (TipoHechoSolicitud.PagoIncierto, _) => 1,
        (TipoHechoSolicitud.PagoConfirmado, _) => 2,
        (_, HitoComplementario.ImposibilidadConfirmada) => 4,
        (_, HitoComplementario.DevolucionAutorizada) => 5,
        (TipoHechoSolicitud.DevolucionCompletada, _) => 6,
        _ => 3
    };

    public string Titulo => Complemento switch
    {
        HitoComplementario.ImposibilidadConfirmada => "Imposibilidad de emisión confirmada",
        HitoComplementario.DevolucionAutorizada => "Devolución autorizada",
        _ => TituloDelHecho
    };

    private string TituloDelHecho => Tipo switch
    {
        null => "Solicitud registrada",
        TipoHechoSolicitud.PagoIncierto => "Pago en verificación",
        TipoHechoSolicitud.PagoConfirmado when EnConciliacion => "Pago en conciliación",
        TipoHechoSolicitud.PagoConfirmado => "Pago confirmado",
        TipoHechoSolicitud.AusenciaDefinitiva => "Cierre sin pago",
        TipoHechoSolicitud.Publicacion => "Documento disponible",
        TipoHechoSolicitud.DevolucionCompletada => "Devolución completada",
        TipoHechoSolicitud.OrdenAnulada => "Orden de pago anulada",
        TipoHechoSolicitud.CancelacionCiudadana => "Cancelación sin pago",
        _ => "Actualización del trámite"
    };
}

public sealed record SeguimientoSolicitudViewModel(IReadOnlyList<ExpedienteSummaryViewModel> Expedientes,
    IReadOnlyList<HitoSolicitudViewModel> Historial, FiltroSeguimiento Filtro, int CuposDisponibles,
    DateTimeOffset AhoraUtc, bool EsDetalle, bool BusquedaHabilitada);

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

public sealed record IndicadorPortal(string Etiqueta, string Valor, string? Nota = null, string? Icono = null);

public sealed record ActividadCiudadanaViewModel(Guid ExpedienteId, TipoActa TipoActa, EstadoExpediente Estado,
    DateTimeOffset FechaActualizacionUtc);

public sealed class HomeDashboardViewModel
{
    public List<IndicadorPortal> IndicadoresMunicipales { get; } = [];
    public int? CuposDisponibles { get; init; }
    public int TramitesActivos { get; init; }
    public int PartidasEntregadas { get; init; }
    public IReadOnlyList<ActividadCiudadanaViewModel> SolicitudesRecientes { get; init; } = [];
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
    string TitularPrincipal, bool Suspendida, bool OriginalVigente, DateTimeOffset FechaRegistroUtc);

public sealed record CatalogoCursor(TipoActa? TipoActa, bool? OriginalVigente, bool? Suspendida,
    DateTimeOffset FechaRegistroUtc, Guid ActaId, string? NumeroActa = null, short? AnioInscripcion = null);

public sealed class ActaListViewModel
{
    public string? NumeroActa { get; set; }
    public short? AnioInscripcion { get; set; }
    public TipoActa? TipoActa { get; set; }
    public bool? OriginalVigente { get; set; }
    public bool? Suspendida { get; set; }
    public string? Siguiente { get; init; }
    public bool CanEdit { get; init; }
    public IReadOnlyCollection<ActaListItemViewModel> Items { get; init; } = [];
}

public class ActaEditViewModel
{
    public Guid? ActaRegistralId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [Required, Display(Name = "Tipo de acta")]
    public TipoActa TipoActa { get; set; }
    [Required, StringLength(40), Display(Name = "Número de acta")]
    public string NumeroActa { get; set; } = string.Empty;
    [Range(1, 9999), Display(Name = "Año registral")]
    public short Anio { get; set; }
    [Range(1, 9999), Display(Name = "Año del hecho")]
    public short? AnioHecho { get; set; }
    [StringLength(500)]
    public string? Motivo { get; set; }
    [Required(ErrorMessage = "Ingresa el nombre del titular o del primer contrayente.")]
    [StringLength(200), Display(Name = "Titular principal")]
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
    public bool Suspendida { get; init; }
    public string? MotivoSuspension { get; init; }
}

public sealed record CoincidenciaRegistral(Guid Id, string Numero, short AnioRegistral, short? AnioHecho, string Principal, string? Segundo,
    byte[] Version, string? Seleccion = null);
public sealed class BusquedaRegistral
{
    public TipoActa? Tipo { get; set; }
    public string? Dni { get; set; }
    public short? AnioHecho { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public IReadOnlyList<CoincidenciaRegistral>? Resultados { get; set; }
}

public sealed record OriginalListItem(Guid Id, int Version, EstadoOriginal Estado, bool? Apto, bool Vigente, Guid Revision);
public sealed record RegistryOriginalsViewModel(Guid ActaId, bool CanUpload, bool CanReview, IReadOnlyList<OriginalListItem> Items);
