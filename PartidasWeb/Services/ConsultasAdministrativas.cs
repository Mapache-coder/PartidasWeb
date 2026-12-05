using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record FiltroAdmin(DateOnly Desde, DateOnly Hasta, TipoActa? Tipo)
{
    private static readonly TimeZoneInfo Peru = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
    public static FiltroAdmin Crear(DateOnly? desde, DateOnly? hasta, TipoActa? tipo, DateTimeOffset ahora)
    {
        var local = TimeZoneInfo.ConvertTime(ahora, Peru);
        var inicio = new DateOnly(local.Year, local.Month, 1);
        return new(desde ?? inicio, hasta ?? inicio.AddMonths(1).AddDays(-1), tipo);
    }
    public bool Valido => Desde >= new DateOnly(1900, 1, 1) && Hasta < DateOnly.MaxValue && Hasta >= Desde &&
        (!Tipo.HasValue || Enum.IsDefined(Tipo.Value));
    public DateTimeOffset DesdeUtc => Medianoche(Desde);
    public DateTimeOffset HastaExclusivoUtc => Medianoche(Hasta.AddDays(1));
    private static DateTimeOffset Medianoche(DateOnly dia) => TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue), Peru);
}

public sealed record IndicadoresAdmin(int Solicitudes, int Entregas, int Activos, int Vencidos, int ATiempo, double? HorasPromedio,
    decimal Bruta, decimal Devuelta)
{
    public double? Cumplimiento => Entregas == 0 ? null : 100.0 * ATiempo / Entregas;
    public decimal Neta => Bruta - Devuelta;
}
public sealed record FilaAdmin(DateTimeOffset Fecha, string Entidad, string Evento, string Estado, string? Actor,
    Guid? Expediente, Guid? Correlacion, decimal? Importe = null, int? Intentos = null, string? ReferenciaActor = null);
public sealed record CargaAdmin(string? Responsable, int Expedientes, string? Etiqueta = null);
public sealed record PanelAdmin(FiltroAdmin Filtro, IndicadoresAdmin Indicadores);
public sealed record ConsultaAdmin(string Titulo, FiltroAdmin Filtro, int Pagina, IReadOnlyList<FilaAdmin> Filas,
    string? Actor = null, string? Accion = null, string? Entidad = null, ResultadoAuditoria? Resultado = null);
public sealed record SupervisionAdmin(FiltroAdmin Filtro, int Pagina, IReadOnlyList<CargaAdmin> Carga, IReadOnlyList<FilaAdmin> Expedientes);

public sealed class ConsultasAdministrativas(AuditoriaDbContext db, IdentityDbContext identity, TimeProvider clock)
{
    public const int LongitudFiltroActor = 200;
    private static readonly HashSet<string> Controladores = typeof(Controllers.AdministracionController).Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(Controller)) && t.Name.EndsWith("Controller", StringComparison.Ordinal))
        .Select(t => t.Name[..^10]).ToHashSet(StringComparer.Ordinal);

    private static readonly HashSet<string> Operaciones = typeof(Controllers.AdministracionController).Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(Controller)) && t.Name.EndsWith("Controller", StringComparison.Ordinal))
        .SelectMany(t => t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance)
            .Where(m => !m.IsSpecialName).Select(m => t.Name[..^10] + "." + m.Name))
        .Concat(["CrearPagoSat", "AgregarActa", "TransicionarExpediente",
            "PERSONAL_ALTA", "PERSONAL_EDICION", "PERSONAL_DESHABILITADO", "PERSONAL_REACTIVADO", "ROLES_ACTUALIZADOS", "PERMISOS_ACTUALIZADOS",
            "DELEGACION_ACTUALIZADA", "ACCESO_MUNICIPAL_SOLICITADO", "ACCESO_MUNICIPAL_CONFIRMADO", "PERSONAL_APROVISIONADO", "ADMIN_RECUPERADO_LOCALMENTE",
            "M03.HechoSolicitud", "M04.Devolucion", "M04.PagoVirtual", "M04.ConfirmarPagoVirtual",
            "M05.Certificacion", "M06.Aviso", "M06.CorreoTramite", "PagosSat.Vencimiento",
            "Cuenta.SesionCiudadana", "Cuenta.SesionMunicipal", "M06.ConfirmEmail", "M06.Login", "M06.ResetPassword", "M06.EmailChanged",
            "IMPOSIBILIDAD_PROPUESTA", "IMPOSIBILIDAD_CONFIRMADA", "IMPOSIBILIDAD_DENEGADA"])
        .ToHashSet(StringComparer.Ordinal);

    public async Task<IndicadoresAdmin> IndicadoresAsync(FiltroAdmin filtro, CancellationToken ct)
    {
        var desde = filtro.DesdeUtc;
        var hasta = filtro.HastaExclusivoUtc;
        var ahora = clock.GetUtcNow();
        var solicitudes = Solicitudes(filtro);
        var entregas = db.EmisionesSimuladas.AsNoTracking().Where(x => x.Estado == EstadoEmisionSimulada.Publicada &&
            x.PublicadaUtc >= desde && x.PublicadaUtc < hasta && solicitudes.Any(s => s.ExpedienteId == x.ExpedienteId));
        var bruta = await db.HechosSolicitudes.Where(x => x.Tipo == TipoHechoSolicitud.PagoConfirmado && x.OcurridoUtc >= desde &&
            x.OcurridoUtc < hasta && x.Moneda == "PEN" && solicitudes.Any(s => s.ExpedienteId == x.ExpedienteId)).SumAsync(x => x.Importe, ct);
        var devuelta = await Devoluciones(filtro).Where(x => x.Estado == EstadoDevolucionSat.Completada && x.CompletadaUtc >= desde &&
            x.CompletadaUtc < hasta).SumAsync(x => (decimal?)x.Importe, ct);
        return new(await solicitudes.CountAsync(x => x.Expediente.FechaCreacionUtc >= desde && x.Expediente.FechaCreacionUtc < hasta, ct),
            await entregas.CountAsync(ct), await solicitudes.CountAsync(x => x.Cupo != null, ct),
            await solicitudes.CountAsync(x => x.Cupo != null && x.PlazoHastaUtc <= ahora, ct),
            await entregas.CountAsync(x => x.PublicadaUtc <= x.Atencion.Solicitud.PlazoHastaUtc, ct),
            await entregas.AverageAsync(x => (double?)EF.Functions.DateDiffSecond(x.Atencion.Solicitud.PagoConfirmadoUtc, x.PublicadaUtc) / 3600.0, ct),
            bruta ?? 0, devuelta ?? 0);
    }

    public async Task<SupervisionAdmin> SupervisionAsync(FiltroAdmin filtro, int pagina, CancellationToken ct)
    {
        var activos = Solicitudes(filtro).Where(x => x.Cupo != null);
        var resumen = activos.Select(x => new
        {
            x.ExpedienteId, x.PlazoHastaUtc, x.Expediente.FechaCreacionUtc, x.Expediente.Estado,
            Responsable = x.Expediente.Estado == EstadoExpediente.Preparacion
                ? DestinatariosHitos.FirmaVigente(db).Where(t => t.ExpedienteId == x.ExpedienteId).Select(t => t.FirmanteId).FirstOrDefault()
                : DestinatariosHitos.TrabajoVigente(db).Where(t => t.ExpedienteId == x.ExpedienteId).Select(t => t.TrabajadorId).FirstOrDefault()
        });
        var trabajadores = await DestinatariosHitos.TrabajoVigente(db).Where(t => t.TrabajadorId != null && activos.Any(x => x.ExpedienteId == t.ExpedienteId))
            .GroupBy(t => t.TrabajadorId).Select(g => new CargaAdmin(g.Key, g.Count(), null)).ToListAsync(ct);
        var firmantes = await DestinatariosHitos.FirmaVigente(db).Where(t => activos.Any(x => x.ExpedienteId == t.ExpedienteId))
            .GroupBy(t => t.FirmanteId).Select(g => new CargaAdmin(g.Key, g.Count(), null)).ToListAsync(ct);
        var carga = trabajadores.Concat(firmantes).GroupBy(x => x.Responsable)
            .Select(g => new CargaAdmin(g.Key, g.Sum(x => x.Expedientes))).OrderByDescending(x => x.Expedientes).ToList();
        var sinAsignacion = await activos.CountAsync(ct) - carga.Sum(x => x.Expedientes);
        if (sinAsignacion > 0) carga.Add(new(null, sinAsignacion));
        var rows = await resumen.OrderBy(x => x.PlazoHastaUtc).ThenBy(x => x.ExpedienteId).Skip(Saltar(pagina)).Take(26).ToListAsync(ct);
        var ids = carga.Select(x => x.Responsable).Concat(rows.Select(x => x.Responsable))
            .OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
        var responsables = await IdentidadMunicipal.Etiquetas(IdentidadMunicipal.Cuentas(identity).Where(u => ids.Contains(u.Id)))
            .ToDictionaryAsync(u => u.Id, u => u.Etiqueta, StringComparer.Ordinal, ct);
        string EtiquetaResponsable(string? id) => id is null ? "Sin asignación" : responsables.GetValueOrDefault(id, "Cuenta no disponible");
        return new(filtro, pagina, carga.Select(x => x with { Etiqueta = EtiquetaResponsable(x.Responsable) }).ToList(),
            rows.Select(x => new FilaAdmin(x.PlazoHastaUtc ?? x.FechaCreacionUtc,
                "Expediente", x.PlazoHastaUtc.HasValue ? "Plazo original" : "Registro sin plazo", x.Estado.ToString(),
                EtiquetaResponsable(x.Responsable), x.ExpedienteId, null)).ToList());
    }

    public async Task<List<FilaAdmin>> PagosAsync(FiltroAdmin filtro, int pagina, CancellationToken ct)
    {
        var desde = filtro.DesdeUtc;
        var hasta = filtro.HastaExclusivoUtc;
        var solicitudes = Solicitudes(filtro);
        var rows = await db.HechosSolicitudes.AsNoTracking().Where(x => x.Tipo == TipoHechoSolicitud.PagoConfirmado && x.OcurridoUtc >= desde &&
                x.OcurridoUtc < hasta && solicitudes.Any(s => s.ExpedienteId == x.ExpedienteId))
            .OrderByDescending(x => x.OcurridoUtc).ThenBy(x => x.Referencia).Skip(Saltar(pagina)).Take(26)
            .Select(x => new { x.OcurridoUtc, x.Resultado, x.ExpedienteId, x.Correlacion, x.Importe }).ToListAsync(ct);
        return rows.Select(x => new FilaAdmin(x.OcurridoUtc, "Pago SAT", "Cobro simulado", x.Resultado, null, x.ExpedienteId, x.Correlacion, x.Importe)).ToList();
    }

    public async Task<List<FilaAdmin>> DevolucionesAsync(FiltroAdmin filtro, int pagina, CancellationToken ct)
    {
        var desde = filtro.DesdeUtc;
        var hasta = filtro.HastaExclusivoUtc;
        var casos = Devoluciones(filtro).Select(x => new { x.Id, x.Estado, x.CompletadaUtc, x.ExpedienteId, x.Importe,
            Alta = db.EventosDevolucionSat.Where(e => e.DevolucionId == x.Id).Min(e => (DateTimeOffset?)e.FechaUtc),
            Correlacion = db.EventosDevolucionSat.Where(e => e.DevolucionId == x.Id).OrderByDescending(e => e.FechaUtc)
                .ThenBy(e => e.Clave).Select(e => (Guid?)e.Correlacion).FirstOrDefault() });
        var rows = await casos.Where(x => (x.CompletadaUtc ?? x.Alta) >= desde && (x.CompletadaUtc ?? x.Alta) < hasta)
            .OrderByDescending(x => x.CompletadaUtc ?? x.Alta).ThenBy(x => x.Id).Skip(Saltar(pagina)).Take(26).ToListAsync(ct);
        return rows.Select(x => new FilaAdmin((x.CompletadaUtc ?? x.Alta)!.Value, "Devolución SAT", "Devolución simulada",
            x.Estado.ToString(), null, x.ExpedienteId, x.Correlacion, x.Importe)).ToList();
    }

    public async Task<List<FilaAdmin>> IncidenciasAsync(FiltroAdmin filtro, int pagina, CancellationToken ct)
    {
        var desde = filtro.DesdeUtc;
        var hasta = filtro.HastaExclusivoUtc;
        var solicitudes = Solicitudes(filtro);
        var rows = await db.CorreosTramite.AsNoTracking().Where(x => x.Intentos > 0 || x.Estado == EstadoCorreoTramite.SinDestinatario)
            .Where(x => x.Estado != EstadoCorreoTramite.Aceptado && x.Aviso.CreadoUtc >= desde && x.Aviso.CreadoUtc < hasta &&
                solicitudes.Any(s => s.ExpedienteId == x.Aviso.ExpedienteId))
            .OrderByDescending(x => x.Aviso.CreadoUtc).ThenBy(x => x.AvisoId).Skip(Saltar(pagina)).Take(26)
            .Select(x => new { x.Aviso.CreadoUtc, x.Aviso.Tipo, x.Estado, x.Aviso.ExpedienteId, x.Aviso.Correlacion, x.Intentos }).ToListAsync(ct);
        return rows.Select(x => new FilaAdmin(x.CreadoUtc, "Comunicaciones", x.Tipo.ToString(), x.Estado.ToString(),
            null, x.ExpedienteId, x.Correlacion, Intentos: x.Intentos)).ToList();
    }

    public async Task<List<FilaAdmin>> AuditoriaAsync(FiltroAdmin filtro, int pagina, string? actor, string? accion, string? entidad,
        ResultadoAuditoria? resultado, CancellationToken ct)
    {
        var desde = filtro.DesdeUtc;
        var hasta = filtro.HastaExclusivoUtc;
        var solicitudes = Solicitudes(filtro);
        var logs = db.AuditoriaLogs.AsNoTracking().Where(x => x.FechaUtc >= desde && x.FechaUtc < hasta &&
            (!filtro.Tipo.HasValue || solicitudes.Any(s => s.ExpedienteId == x.ExpedienteId)));
        if (actor?.Length > LongitudFiltroActor ||
            !string.IsNullOrWhiteSpace(accion) && !OperacionSegura(accion) ||
            !string.IsNullOrWhiteSpace(entidad) && !EntidadSegura(entidad, null)) return [];
        // Los eventos guardan seudónimos. Solo se calcula la correspondencia para cuentas municipales, sin leer perfiles ciudadanos.
        var municipales = await IdentidadMunicipal.Etiquetas(IdentidadMunicipal.Cuentas(identity)).ToListAsync(ct);
        var porReferencia = municipales.ToLookup(u => Filters.PortalAuditMiddleware.PseudonimoActor(u.Id), StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(actor))
        {
            var criterio = actor.Trim();
            var referencias = porReferencia.Where(grupo => grupo.Any(u =>
                    string.Equals(u.NombreCompleto, criterio, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(u.Usuario, criterio, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(u.Id, criterio, StringComparison.OrdinalIgnoreCase)))
                .Select(grupo => grupo.Key).Append(ActorSeguro(criterio)).OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
            if (referencias.Length == 0) return [];
            logs = logs.Where(x => x.ActorId != null && referencias.Contains(x.ActorId));
        }
        if (!string.IsNullOrWhiteSpace(accion)) logs = logs.Where(x => x.Operacion == accion);
        if (!string.IsNullOrWhiteSpace(entidad)) logs = logs.Where(x => x.Recurso == entidad || x.Recurso.StartsWith(entidad + ":"));
        if (resultado.HasValue) logs = logs.Where(x => x.Resultado == resultado);
        var rows = await logs.OrderByDescending(x => x.FechaUtc).ThenByDescending(x => x.AuditoriaLogId)
            .Skip(Saltar(pagina)).Take(26).Select(x => new { x.FechaUtc, x.Recurso, x.Operacion, x.Resultado, x.ActorId, x.ExpedienteId, x.CorrelationId }).ToListAsync(ct);
        return rows.Select(x => new FilaAdmin(x.FechaUtc, EntidadSegura(x.Recurso, x.ExpedienteId) ? x.Recurso : "Entidad registrada",
            OperacionSegura(x.Operacion) ? x.Operacion : "Operación registrada", x.Resultado.ToString(),
            EtiquetaActor(x.ActorId), x.ExpedienteId, x.CorrelationId, ReferenciaActor: ActorSeguro(x.ActorId))).ToList();

        string EtiquetaActor(string? referencia)
        {
            if (string.IsNullOrWhiteSpace(referencia)) return "Anónimo";
            if (EsModulo(referencia)) return "Sistema";
            var cuentas = porReferencia[referencia];
            return cuentas.Count() == 1 ? cuentas.First().Etiqueta : "Identidad reservada o cuenta no disponible";
        }
    }

    private IQueryable<SolicitudCiudadana> Solicitudes(FiltroAdmin filtro) => db.SolicitudesCiudadanas.AsNoTracking()
        .Where(x => !filtro.Tipo.HasValue || x.Expediente.TipoActa == filtro.Tipo);
    private IQueryable<DevolucionSatV2> Devoluciones(FiltroAdmin filtro) => db.DevolucionesSatV2.AsNoTracking()
        .Where(x => !filtro.Tipo.HasValue || x.Solicitud.Expediente.TipoActa == filtro.Tipo);
    private static int Saltar(int pagina) => (Math.Clamp(pagina, 1, 10_000) - 1) * 25;
    private static bool EsModulo(string? id) => id is "M01" or "M02" or "M03" or "M04" or "M05" or "M06" or "M07" or "M08";
    private static string? ActorSeguro(string? id) => id is { Length: 20 } && id.All(EsCaracterDePseudonimo) ||
        EsModulo(id) ? id : null;
    private static bool EntidadSegura(string valor, Guid? expediente) => Controladores.Contains(valor) ||
        valor is "M01" or "M02" or "M03" or "M04" or "M05" or "M06" or "M07" or "M08" or "CuentaMunicipal" ||
        valor.StartsWith("CuentaMunicipal:", StringComparison.Ordinal) && valor.Length == 36 && valor[16..].All(EsCaracterDePseudonimo) ||
        expediente.HasValue && Guid.TryParse(valor, out var clave) && clave == expediente;

    private static bool EsCaracterDePseudonimo(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_';

    private static bool OperacionSegura(string valor) => Operaciones.Contains(valor) || valor is "M03.Atencion.ASIGNADA" or
        "M03.Atencion.REASIGNADA" or "M03.Atencion.EN_COLA" or "M03.Atencion.PREPARACION_INVALIDADA" or "M03.Atencion.REVALIDACION_PREPARACION" or
        "M03.Atencion.PREPARADA" or "M03.Atencion.CARGADA" or "M03.Atencion.REVISADA";
}
