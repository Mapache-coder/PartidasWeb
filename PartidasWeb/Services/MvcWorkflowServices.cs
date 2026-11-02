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

    public async Task<HomeDashboardViewModel> GetDashboardAsync(bool isOperator, CancellationToken cancellationToken = default)
    {
        var expedientes = db.Expedientes.AsNoTracking();
        return new HomeDashboardViewModel
        {
            ExpedientesEnRevision = await expedientes.CountAsync(x => x.Estado == EstadoExpediente.EnRevision, cancellationToken),
            ActasRegistradas = await db.ActasRegistrales.AsNoTracking().CountAsync(cancellationToken),
            SolicitudesAtendidas = await expedientes.CountAsync(x => x.Estado == EstadoExpediente.Firmado || x.Estado == EstadoExpediente.Entregado, cancellationToken),
            AlertasPendientes = await expedientes.CountAsync(x => x.Estado == EstadoExpediente.Subsanacion, cancellationToken),
            IsOperator = isOperator
        };
    }

    public async Task<List<OperatorInboxItemViewModel>> GetOperatorInboxAsync(InboxFilterViewModel filter, CancellationToken cancellationToken = default)
    {
        var query = db.Expedientes.AsNoTracking().Where(x => x.Estado == EstadoExpediente.EnRevision || x.Estado == EstadoExpediente.Subsanacion);
        if (filter.Estado.HasValue)
            query = query.Where(x => x.Estado == filter.Estado.Value);
        if (filter.Desde.HasValue)
            query = query.Where(x => x.FechaActualizacionUtc >= filter.Desde.Value);
        if (filter.Hasta.HasValue)
            query = query.Where(x => x.FechaActualizacionUtc < filter.Hasta.Value.AddDays(1));
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(x => x.NumeroExpediente.Contains(filter.Search) || x.CiudadanoId.Contains(filter.Search));
        return await query.OrderBy(x => x.FechaActualizacionUtc)
            .Select(x => new OperatorInboxItemViewModel(x.ExpedienteId, x.NumeroExpediente, x.TipoActa, x.Estado, x.FechaActualizacionUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<List<ActaListItemViewModel>> GetActasAsync(TipoActa? tipo, EstadoExpediente? estado, CancellationToken cancellationToken = default) =>
        db.ActasRegistrales.AsNoTracking()
            .Where(x => !tipo.HasValue || x.TipoActa == tipo)
            .Where(x => !estado.HasValue || x.Expediente.Estado == estado)
            .OrderByDescending(x => x.FechaRegistroUtc)
            .Select(x => new ActaListItemViewModel(x.ActaRegistralId, x.ExpedienteId, x.TipoActa, x.NumeroActa, x.Anio, x.TitularPrincipal, x.Expediente.Estado))
            .ToListAsync(cancellationToken);

    public async Task<ReportsViewModel> GetReportsAsync(CancellationToken cancellationToken = default)
    {
        return await db.Expedientes.AsNoTracking().GroupBy(_ => 1).Select(g => new ReportsViewModel
        {
            TotalExpedientes = g.Count(),
            Pendientes = g.Count(x => x.Estado == EstadoExpediente.PendientePago),
            EnRevision = g.Count(x => x.Estado == EstadoExpediente.EnRevision),
            Observados = g.Count(x => x.Estado == EstadoExpediente.Subsanacion),
            Aprobados = g.Count(x => x.Estado == EstadoExpediente.Firmado || x.Estado == EstadoExpediente.Entregado)
        }).FirstOrDefaultAsync(cancellationToken) ?? new ReportsViewModel();
    }

    public Task<ActaDetailsViewModel?> GetActaDetailsAsync(Guid id, bool canEdit, CancellationToken cancellationToken = default) =>
        db.ActasRegistrales.AsNoTracking().Where(x => x.ActaRegistralId == id)
            .Select(x => new ActaDetailsViewModel
            {
                ActaRegistralId = x.ActaRegistralId,
                ExpedienteId = x.ExpedienteId,
                TipoActa = x.TipoActa,
                NumeroActa = x.NumeroActa,
                Anio = x.Anio,
                TitularPrincipal = x.TitularPrincipal,
                TitularSecundario = x.TitularSecundario,
                DniTitularPrincipal = x.DniTitularPrincipal,
                DniTitularSecundario = x.DniTitularSecundario,
                Estado = x.Expediente.Estado,
                FechaRegistroUtc = x.FechaRegistroUtc,
                CanEdit = canEdit,
                RowVersion = null
            }).SingleOrDefaultAsync(cancellationToken);

    public async Task<ActaRegistral> CreateActaAsync(ActaEditViewModel model, string ciudadanoId, CancellationToken cancellationToken = default)
    {
        var expediente = new Expediente
        {
            NumeroExpediente = $"RC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
            CiudadanoId = ciudadanoId,
            TipoActa = model.TipoActa,
            Estado = EstadoExpediente.Borrador
        };
        var acta = new ActaRegistral
        {
            Expediente = expediente,
            TipoActa = model.TipoActa,
            NumeroActa = model.NumeroActa,
            Anio = model.Anio,
            TitularPrincipal = model.TitularPrincipal,
            TitularSecundario = model.TitularSecundario,
            DniTitularPrincipal = model.DniTitularPrincipal,
            DniTitularSecundario = model.DniTitularSecundario,
            DocumentoFuenteHash = new string('0', 64),
            DocumentoFuenteRef = "pendiente"
        };
        db.ActasRegistrales.Add(acta);
        await db.SaveChangesAsync(cancellationToken);
        return acta;
    }

    public async Task<PublicValidationViewModel> GetPublicValidationAsync(Guid? expedienteId, bool isInternalReview, CancellationToken cancellationToken = default)
    {
        var acta = expedienteId.HasValue
            ? await db.ActasRegistrales.AsNoTracking().Where(x => x.ExpedienteId == expedienteId.Value).Select(x => new
            {
                x.ExpedienteId,
                x.NumeroActa,
                x.TipoActa,
                x.Anio,
                x.TitularPrincipal,
                x.OcrEstado
            }).SingleOrDefaultAsync(cancellationToken)
            : null;
        return new PublicValidationViewModel
        {
            ExpedienteId = expedienteId,
            NumeroActa = acta?.NumeroActa,
            TipoActa = acta?.TipoActa,
            Anio = acta?.Anio,
            TitularPrincipal = acta?.TitularPrincipal,
            Encontrado = acta is not null,
            FirmaValida = acta?.OcrEstado == EstadoOcr.Validado,
            IsInternalReview = isInternalReview
        };
    }

    public async Task<bool> UpdateActaAsync(ActaEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!model.ActaRegistralId.HasValue)
            return false;
        var acta = await db.ActasRegistrales.SingleOrDefaultAsync(x => x.ActaRegistralId == model.ActaRegistralId.Value, cancellationToken);
        if (acta is null)
            return false;
        acta.TipoActa = model.TipoActa;
        acta.NumeroActa = model.NumeroActa;
        acta.Anio = model.Anio;
        acta.TitularPrincipal = model.TitularPrincipal;
        acta.TitularSecundario = model.TitularSecundario;
        acta.DniTitularPrincipal = model.DniTitularPrincipal;
        acta.DniTitularSecundario = model.DniTitularSecundario;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
