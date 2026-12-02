using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class ActaDuplicadaException : Exception;

public sealed class MvcWorkflowServices(AuditoriaDbContext db)
{
    public Task<ActaSearchResultViewModel?> FindActaAsync(ActaSearchViewModel model, CancellationToken cancellationToken = default) =>
        db.ActasRegistrales.AsNoTracking()
            .Where(x => x.TipoActa == model.TipoActa && x.NumeroActa == model.NumeroActa && x.Anio == model.Anio)
            .Select(x => new ActaSearchResultViewModel(x.TipoActa, x.NumeroActa, x.Anio))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<List<ExpedienteSummaryViewModel>> GetCitizenExpedientesAsync(string ciudadanoId, Guid? id, CancellationToken cancellationToken) =>
        db.Expedientes.AsNoTracking()
            .Where(x => x.CiudadanoId == ciudadanoId && (!id.HasValue || x.ExpedienteId == id))
            .OrderByDescending(x => x.FechaActualizacionUtc)
            .Select(x => new ExpedienteSummaryViewModel(x.ExpedienteId, x.NumeroExpediente, x.TipoActa, x.Estado, x.FechaActualizacionUtc))
            .ToListAsync(cancellationToken);

    public Task<bool> CanSubsanarAsync(Guid id, string owner, CancellationToken cancellationToken) =>
        db.Expedientes.AnyAsync(x => x.ExpedienteId == id && x.CiudadanoId == owner &&
            x.Estado == EstadoExpediente.Subsanacion, cancellationToken);

    private IQueryable<Expediente> AssignedWork(IReadOnlyCollection<Guid> assignedIds) =>
        db.Expedientes.AsNoTracking().Where(x => assignedIds.Contains(x.ExpedienteId) &&
            (x.Estado == EstadoExpediente.EnRevision || x.Estado == EstadoExpediente.Subsanacion) &&
            x.Pagos.Any(p => p.Estado == EstadoPagoSat.Confirmada));

    public Task<bool> CanReviewAsync(Guid id, IReadOnlyCollection<Guid> assignedIds, CancellationToken cancellationToken) =>
        assignedIds.Count == 0 ? Task.FromResult(false) : AssignedWork(assignedIds)
            .AnyAsync(x => x.ExpedienteId == id && x.Estado == EstadoExpediente.EnRevision, cancellationToken);

    public async Task<HomeDashboardViewModel> GetDashboardAsync(bool isOperator, bool canReadReports, CancellationToken cancellationToken = default)
    {
        if (!canReadReports)
            return new HomeDashboardViewModel { IsOperator = isOperator };

        var expedientes = db.Expedientes.AsNoTracking();
        return new HomeDashboardViewModel
        {
            ExpedientesEnRevision = await expedientes.CountAsync(x => x.Estado == EstadoExpediente.EnRevision, cancellationToken),
            ActasRegistradas = await db.ActasRegistrales.AsNoTracking().CountAsync(cancellationToken),
            SolicitudesAtendidas = await expedientes.CountAsync(x => x.Estado == EstadoExpediente.Firmado || x.Estado == EstadoExpediente.Entregado, cancellationToken),
            AlertasPendientes = await expedientes.CountAsync(x => x.Estado == EstadoExpediente.Subsanacion, cancellationToken),
            IsOperator = isOperator,
            CanReadReports = true
        };
    }

    public async Task<List<OperatorInboxItemViewModel>> GetOperatorInboxAsync(InboxFilterViewModel filter, IReadOnlyCollection<Guid> assignedIds, CancellationToken cancellationToken = default)
    {
        if (assignedIds.Count == 0)
            return [];

        var query = AssignedWork(assignedIds);
        if (filter.Estado.HasValue)
            query = query.Where(x => x.Estado == filter.Estado.Value);
        if (filter.Desde.HasValue)
            query = query.Where(x => x.FechaActualizacionUtc >= filter.Desde.Value);
        if (filter.Hasta.HasValue)
            query = query.Where(x => x.FechaActualizacionUtc < filter.Hasta.Value.AddDays(1));
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(x => x.NumeroExpediente.Contains(filter.Search));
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

    public async Task<ReportsViewModel> GetReportsAsync(IReadOnlyCollection<Guid>? assignedIds, CancellationToken cancellationToken = default)
    {
        if (assignedIds is { Count: 0 })
            return new ReportsViewModel();

        var query = db.Expedientes.AsNoTracking();
        if (assignedIds is not null)
            query = query.Where(x => assignedIds.Contains(x.ExpedienteId));

        return await query.GroupBy(_ => 1).Select(g => new ReportsViewModel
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
                RowVersion = Convert.ToBase64String(x.RowVersion)
            }).SingleOrDefaultAsync(cancellationToken);

    public async Task<ActaRegistral> CreateActaAsync(ActaEditViewModel model, CancellationToken cancellationToken = default)
    {
        await EnsureAvailableKeyAsync(model, null, cancellationToken);
        var expediente = new Expediente
        {
            NumeroExpediente = $"RC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
            // The legacy foreign key requires a draft; it has no citizen owner.
            CiudadanoId = "@catalogo",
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
        await SaveActaAsync(acta, expediente, cancellationToken);
        return acta;
    }

    public async Task<bool> UpdateActaAsync(ActaEditViewModel model, byte[] expectedVersion, CancellationToken cancellationToken = default)
    {
        if (!model.ActaRegistralId.HasValue)
            return false;
        var acta = await db.ActasRegistrales.SingleOrDefaultAsync(x => x.ActaRegistralId == model.ActaRegistralId.Value, cancellationToken);
        if (acta is null || !acta.RowVersion.SequenceEqual(expectedVersion))
            return false;

        await EnsureAvailableKeyAsync(model, acta.ActaRegistralId, cancellationToken);
        db.Entry(acta).Property(x => x.RowVersion).OriginalValue = expectedVersion;
        acta.TipoActa = model.TipoActa;
        acta.NumeroActa = model.NumeroActa;
        acta.Anio = model.Anio;
        acta.TitularPrincipal = model.TitularPrincipal;
        acta.TitularSecundario = model.TitularSecundario;
        acta.DniTitularPrincipal = model.DniTitularPrincipal;
        acta.DniTitularSecundario = model.DniTitularSecundario;
        try
        {
            await SaveActaAsync(acta, null, cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private async Task EnsureAvailableKeyAsync(ActaEditViewModel model, Guid? currentId, CancellationToken cancellationToken)
    {
        if (await db.ActasRegistrales.AnyAsync(acta =>
            acta.TipoActa == model.TipoActa && acta.NumeroActa == model.NumeroActa && acta.Anio == model.Anio &&
            (!currentId.HasValue || acta.ActaRegistralId != currentId), cancellationToken))
            throw new ActaDuplicadaException();
    }

    private async Task SaveActaAsync(ActaRegistral acta, Expediente? newExpediente, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            db.Entry(acta).State = EntityState.Detached;
            if (newExpediente is not null)
                db.Entry(newExpediente).State = EntityState.Detached;

            if (IsRegistryKeyViolation(exception))
                throw new ActaDuplicadaException();
            throw;
        }
    }

    private static bool IsRegistryKeyViolation(DbUpdateException exception)
    {
        if (exception.InnerException is not SqlException sql)
            return false;

        const string index = "UX_ActasRegistrales_Tipo_Numero_Anio";
        const string table = "dbo.ActasRegistrales";
        foreach (SqlError error in sql.Errors)
        {
            if (error.Number is not (2601 or 2627))
                continue;

            // The first two quoted values identify the object and index (2601) or constraint and object (2627).
            var identifiers = Regex.Matches(error.Message, "'([^']+)'");
            if (identifiers.Count >= 2 &&
                identifiers[0].Groups[1].Value == (error.Number == 2601 ? table : index) &&
                identifiers[1].Groups[1].Value == (error.Number == 2601 ? index : table))
                return true;
        }

        return false;
    }
}
