using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class HitosComunicaciones(AuditoriaDbContext db, DestinatariosHitos personal, SolicitudesCiudadanas m03,
    AvisosOperativos avisos, TimeProvider clock)
{
    public async Task<int> RevisarAsync(CancellationToken ct)
    {
        var ahora = clock.GetUtcNow();
        var expedientes = await Elegibles().Where(x => x.PagoConfirmadoUtc <= ahora.AddHours(-24))
            .OrderBy(x => x.PlazoHastaUtc).Select(x => new { x.ExpedienteId, x.SolicitanteId }).ToListAsync(ct);
        var cantidad = 0;
        foreach (var expediente in expedientes)
            cantidad += await RegistrarAsync(expediente.ExpedienteId, expediente.SolicitanteId, ct);
        return cantidad;
    }

    private async Task<int> RegistrarAsync(Guid id, string solicitante, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(AtencionPagadaService.DispatchLock, ct);
        if (tx is null) return 0;
        await m03.BloquearSolicitanteAsync(solicitante, ct);
        var solicitud = await Elegibles().Where(x => x.ExpedienteId == id)
            .Select(x => new { x.PagoConfirmadoUtc, x.PlazoHastaUtc, x.Expediente.Estado }).SingleOrDefaultAsync(ct);
        if (solicitud is null) return 0;
        var ahora = clock.GetUtcNow();
        var registrados = await db.HitosComunicacion.Where(x => x.ExpedienteId == id).Select(x => x.Tipo).ToListAsync(ct);
        var entregados = await db.AvisosTramite.AsNoTracking().Where(x => x.ExpedienteId == id && x.HechoId == id &&
                (x.Ambito == AmbitoAvisoTramite.Responsable || x.Ambito == AmbitoAvisoTramite.Supervisor))
            .Select(x => new { x.Tipo, x.DestinatarioId, x.Ambito }).ToListAsync(ct);
        var hitos = new[]
        {
            (TipoAvisoTramite.Alerta24, solicitud.PagoConfirmadoUtc!.Value.AddHours(24)),
            (TipoAvisoTramite.Alerta36, solicitud.PagoConfirmadoUtc.Value.AddHours(36)),
            (TipoAvisoTramite.Vencimiento48, solicitud.PlazoHastaUtc!.Value)
        };
        var vencidos = hitos.Where(x => x.Item2 <= ahora).ToList();
        if (vencidos.Count == 0) return 0;
        var responsable = await ResponsableAsync(id, solicitud.Estado, ct);
        var supervisores = await personal.Personal(PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos).ToListAsync(ct);
        var resultado = 0;
        foreach (var (tipo, _) in vencidos)
        {
            var obligaciones = new List<(string Destinatario, AmbitoAvisoTramite Ambito)>();
            if (responsable is not null) obligaciones.Add((responsable, AmbitoAvisoTramite.Responsable));
            if (responsable is null || tipo != TipoAvisoTramite.Alerta24)
                obligaciones.AddRange(supervisores.Select(s => (s, AmbitoAvisoTramite.Supervisor)));
            var pendientes = obligaciones.Where(p => !entregados.Any(e => e.Tipo == tipo && e.Ambito == p.Ambito &&
                string.Equals(e.DestinatarioId, p.Destinatario, StringComparison.OrdinalIgnoreCase))).ToList();
            if (pendientes.Count == 0) continue;
            if (!registrados.Contains(tipo))
                db.HitosComunicacion.Add(new() { ExpedienteId = id, Tipo = tipo, RegistradoUtc = ahora });
            var correlacion = Guid.NewGuid();
            foreach (var (destinatario, ambito) in pendientes)
                avisos.Registrar(id, id, tipo, destinatario, correlacion, ambito);
            resultado++;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        db.ChangeTracker.Clear();
        return resultado;
    }

    private async Task<string?> ResponsableAsync(Guid id, EstadoExpediente estado, CancellationToken ct)
    {
        if (estado == EstadoExpediente.Preparacion)
        {
            var firmante = await DestinatariosHitos.FirmaVigente(db).Where(x => x.ExpedienteId == id)
                .Select(x => x.FirmanteId).SingleOrDefaultAsync(ct);
            return firmante is not null && await personal.Personal(PortalPolicies.Firmante, PortalPolicies.FirmarEmisionSimulada).AnyAsync(x => x == firmante, ct)
                ? firmante : null;
        }
        if (estado is not (EstadoExpediente.EnRevision or EstadoExpediente.Subsanacion)) return null;
        var trabajador = await DestinatariosHitos.TrabajoVigente(db).Where(x => x.ExpedienteId == id)
            .Select(x => x.TrabajadorId).SingleOrDefaultAsync(ct);
        return trabajador is not null && await personal.Personal(PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente).AnyAsync(x => x == trabajador, ct)
            ? trabajador : null;
    }

    private IQueryable<SolicitudCiudadana> Elegibles() => db.SolicitudesCiudadanas.AsNoTracking().Where(x =>
        x.PagoConfirmadoUtc != null && x.PlazoHastaUtc != null && x.Cupo != null &&
        x.Expediente.Estado != EstadoExpediente.Entregado && x.Expediente.Estado != EstadoExpediente.Devuelta &&
        x.Expediente.Estado != EstadoExpediente.CerradaSinPago);

}
