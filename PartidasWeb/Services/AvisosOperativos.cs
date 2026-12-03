using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class AvisosOperativos(AuditoriaDbContext db, TimeProvider clock, DestinatariosHitos personal)
{
    internal void Registrar(Guid expediente, Guid hecho, TipoAvisoTramite tipo, string destinatario, Guid correlacion,
        AmbitoAvisoTramite ambito = AmbitoAvisoTramite.Ciudadano)
    {
        var aviso = new AvisoTramite { ExpedienteId = expediente, HechoId = hecho, Tipo = tipo,
            DestinatarioId = destinatario, Correlacion = correlacion, CreadoUtc = clock.GetUtcNow(), Ambito = ambito };
        db.AvisosTramite.Add(aviso);
        if (tipo is TipoAvisoTramite.PagoConfirmado or TipoAvisoTramite.DocumentoDisponible or
            TipoAvisoTramite.DevolucionAutorizada or TipoAvisoTramite.DevolucionCompletada or
            TipoAvisoTramite.EmisionFisicoIrrecuperable or TipoAvisoTramite.EmisionIlegible or
            TipoAvisoTramite.EmisionInconsistente or TipoAvisoTramite.EmisionImposible)
            db.CorreosTramite.Add(new() { Aviso = aviso, ProximoUtc = aviso.CreadoUtc });
        Auditar(db, aviso, "M06.Aviso", "AVISO_REGISTRADO", ResultadoAuditoria.Exito, aviso.CreadoUtc);
    }

    public async Task<List<AvisoTramite>> BandejaAsync(string destinatario, bool? leidos, CancellationToken ct, bool institucional = false) =>
        await (await VisiblesAsync(destinatario, institucional, ct)).AsNoTracking()
            .Where(x => !leidos.HasValue || (x.LeidoUtc != null) == leidos.Value)
            .OrderByDescending(x => x.CreadoUtc).ThenByDescending(x => x.Id).ToListAsync(ct);

    public async Task<int> NoLeidosAsync(string destinatario, bool institucional, CancellationToken ct) =>
        await (await VisiblesAsync(destinatario, institucional, ct)).CountAsync(x => x.LeidoUtc == null, ct);

    public async Task<AvisoTramite?> ConsultarAsync(string destinatario, Guid avisoId, bool institucional, CancellationToken ct) =>
        await (await VisiblesAsync(destinatario, institucional, ct)).AsNoTracking().SingleOrDefaultAsync(x => x.Id == avisoId, ct);

    public async Task<bool> LeerAsync(string destinatario, Guid avisoId, CancellationToken ct, bool institucional = false)
    {
        var propios = (await VisiblesAsync(destinatario, institucional, ct)).Where(x => x.Id == avisoId);
        var ahora = clock.GetUtcNow();
        var actualizados = await propios.Where(x => x.LeidoUtc == null).ExecuteUpdateAsync(x => x.SetProperty(a => a.LeidoUtc, ahora), ct);
        return actualizados != 0 || await propios.AnyAsync(ct);
    }

    private async Task<IQueryable<AvisoTramite>> VisiblesAsync(string destinatario, bool institucional, CancellationToken ct)
    {
        var propios = db.AvisosTramite.Where(x => x.DestinatarioId == destinatario);
        if (!institucional)
            return propios.Where(x => x.Ambito == AmbitoAvisoTramite.Ciudadano &&
                db.SolicitudesCiudadanas.Any(s => s.ExpedienteId == x.ExpedienteId && s.SolicitanteId == destinatario));
        var trabajador = await personal.Personal(PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente).AnyAsync(x => x == destinatario, ct);
        var firmante = await personal.Personal(PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada).AnyAsync(x => x == destinatario, ct);
        var supervisor = await personal.Personal(PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos).AnyAsync(x => x == destinatario, ct);
        var trabajo = DestinatariosHitos.TrabajoVigente(db);
        var firma = DestinatariosHitos.FirmaVigente(db);
        return propios.Where(x => x.Ambito == AmbitoAvisoTramite.Supervisor && supervisor ||
            x.Ambito == AmbitoAvisoTramite.Responsable &&
            (trabajador && trabajo.Any(t => t.ExpedienteId == x.ExpedienteId && t.TrabajadorId == destinatario) ||
             firmante && firma.Any(t => t.ExpedienteId == x.ExpedienteId && t.FirmanteId == destinatario)));
    }

    internal static void Auditar(AuditoriaDbContext db, AvisoTramite aviso, string operacion, string codigo,
        ResultadoAuditoria resultado, DateTimeOffset ahora) => db.AuditoriaLogs.Add(new()
    {
        ExpedienteId = aviso.ExpedienteId, ActorId = "M06", CorrelationId = aviso.Correlacion, Operacion = operacion,
        Recurso = "M06", CodigoError = codigo, Resultado = resultado, FechaUtc = ahora
    });

    public static string Texto(TipoAvisoTramite tipo) => tipo switch
    {
        TipoAvisoTramite.SolicitudRegistrada => "Tu solicitud se registró.",
        TipoAvisoTramite.PagoConfirmado => "Se confirmó el pago simulado de tu solicitud.",
        TipoAvisoTramite.DocumentoDisponible => "Tu documento está disponible en el portal.",
        TipoAvisoTramite.DevolucionAutorizada => "Se autorizó tu devolución simulada.",
        TipoAvisoTramite.DevolucionDenegada => "Se denegó tu devolución simulada.",
        TipoAvisoTramite.DevolucionCompletada => "Se completó tu devolución simulada.",
        TipoAvisoTramite.Alerta24 => "El trámite alcanzó las 24 horas desde el pago.",
        TipoAvisoTramite.Alerta36 => "El trámite alcanzó las 36 horas desde el pago.",
        TipoAvisoTramite.Vencimiento48 => "El trámite alcanzó el vencimiento de 48 horas.",
        TipoAvisoTramite.FirmaSinRelevo => "El expediente sigue pendiente de firma. No hay un firmante elegible.",
        TipoAvisoTramite.ColaSinTrabajador => "El expediente sigue en cola. No hay un trabajador disponible.",
        TipoAvisoTramite.EmisionFisicoIrrecuperable => "No se puede emitir tu partida porque no fue posible recuperar el acta física.",
        TipoAvisoTramite.EmisionIlegible => "No se puede emitir tu partida porque el acta no es legible y no se pudo corregir.",
        TipoAvisoTramite.EmisionInconsistente => "No se puede emitir tu partida por una inconsistencia registral que no se pudo resolver.",
        TipoAvisoTramite.EmisionImposible => "La revisión confirmó que no es posible emitir tu partida. Consulta el seguimiento de tu trámite.",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };
}
