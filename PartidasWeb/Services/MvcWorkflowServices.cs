using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class MvcWorkflowServices(AuditoriaDbContext db)
{
    public async Task<Expediente?> CreateExpedienteAsync(CreateExpedienteViewModel model, string ciudadanoId, CancellationToken cancellationToken = default)
    {
        var expediente = new Expediente
        {
            NumeroExpediente = $"RC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
            CiudadanoId = ciudadanoId,
            CorreoContacto = model.CorreoContacto,
            TipoActa = model.TipoActa!.Value,
            Estado = EstadoExpediente.PendientePago
        };
        var acta = new ActaRegistral
        {
            ExpedienteId = expediente.ExpedienteId,
            TipoActa = model.TipoActa.Value,
            NumeroActa = model.NumeroActa,
            Anio = model.Anio,
            TitularPrincipal = ciudadanoId,
            DocumentoFuenteHash = new string('0', 64),
            DocumentoFuenteRef = "pendiente"
        };
        expediente.Actas.Add(acta);
        db.Expedientes.Add(expediente);
        await db.SaveChangesAsync(cancellationToken);
        return expediente;
    }

    public Task<ActaSearchResultViewModel?> FindActaAsync(ActaSearchViewModel model, CancellationToken cancellationToken = default) =>
        db.ActasRegistrales.AsNoTracking()
            .Where(x => x.TipoActa == model.TipoActa && x.NumeroActa == model.NumeroActa && x.Anio == model.Anio)
            .Select(x => new ActaSearchResultViewModel(x.ActaRegistralId, x.TipoActa, x.NumeroActa, x.Anio, x.TitularPrincipal))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<List<ExpedienteSummaryViewModel>> GetCitizenExpedientesAsync(string ciudadanoId, CancellationToken cancellationToken = default) =>
        db.Expedientes.AsNoTracking()
            .Where(x => x.CiudadanoId == ciudadanoId)
            .OrderByDescending(x => x.FechaActualizacionUtc)
            .Select(x => new ExpedienteSummaryViewModel(x.ExpedienteId, x.NumeroExpediente, x.TipoActa, x.Estado, x.FechaActualizacionUtc))
            .ToListAsync(cancellationToken);

    public Task<List<OperatorInboxItemViewModel>> GetOperatorInboxAsync(CancellationToken cancellationToken = default) =>
        db.Expedientes.AsNoTracking()
            .Where(x => x.Estado == EstadoExpediente.EnRevision || x.Estado == EstadoExpediente.Subsanacion)
            .OrderBy(x => x.FechaActualizacionUtc)
            .Select(x => new OperatorInboxItemViewModel(x.ExpedienteId, x.NumeroExpediente, x.TipoActa, x.Estado, x.FechaActualizacionUtc))
            .ToListAsync(cancellationToken);
}
