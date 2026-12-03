using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class ActaDuplicadaException : Exception;

public sealed class MvcWorkflowServices(AuditoriaDbContext db)
{
    public Task<bool> FindActaAsync(ActaSearchViewModel model, CancellationToken cancellationToken = default) =>
        RegistryKey.Find(db, model.TipoActa!.Value, model.NumeroActa, model.Anio)
            .AnyAsync(x => x.VisibleEnConsulta, cancellationToken);

    public Task<bool> HasPotentialMatchAsync(ActaEditViewModel model, CancellationToken cancellationToken) =>
        RegistryKey.HasPotentialMatchAsync(db, new ActaRegistral
        {
            ActaRegistralId = model.ActaRegistralId ?? Guid.Empty,
            TitularPrincipal = model.TitularPrincipal,
            TitularSecundario = model.TitularSecundario,
            DniTitularPrincipal = model.DniTitularPrincipal,
            DniTitularSecundario = model.DniTitularSecundario
        }, cancellationToken);

    public Task<List<ExpedienteSummaryViewModel>> GetCitizenExpedientesAsync(string ciudadanoId, Guid? id, CancellationToken cancellationToken) =>
        db.Expedientes.AsNoTracking()
            .Where(x => x.SolicitudCiudadana == null && x.CiudadanoId == ciudadanoId && (!id.HasValue || x.ExpedienteId == id))
            .OrderByDescending(x => x.FechaActualizacionUtc)
            .Select(x => new ExpedienteSummaryViewModel(x.ExpedienteId, x.NumeroExpediente, x.TipoActa, x.Estado,
                x.FechaActualizacionUtc, null, null, null, null, false, null, null, false, false, null, null))
            .ToListAsync(cancellationToken);

    public Task<bool> CanSubsanarAsync(Guid id, string owner, CancellationToken cancellationToken) =>
        db.Expedientes.AnyAsync(x => x.SolicitudCiudadana == null && x.ExpedienteId == id && x.CiudadanoId == owner &&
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
            .Where(x => !estado.HasValue || x.Expediente != null && x.Expediente.Estado == estado)
            .OrderByDescending(x => x.FechaRegistroUtc)
            .Select(x => new ActaListItemViewModel(x.ActaRegistralId, x.TipoActa, x.NumeroActa, x.Anio,
                x.TitularPrincipal, x.Expediente == null ? null : x.Expediente.Estado))
            .ToListAsync(cancellationToken);

    public async Task<ReportsViewModel> GetReportsAsync(IReadOnlyCollection<Guid> assignedIds, CancellationToken cancellationToken = default)
    {
        if (assignedIds.Count == 0)
            return new ReportsViewModel();

        var query = db.Expedientes.AsNoTracking().Where(x => assignedIds.Contains(x.ExpedienteId));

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
                AnioHecho = x.AnioHecho,
                Suspendida = x.Suspendida,
                MotivoSuspension = canEdit ? x.MotivoSuspension : null,
                TitularPrincipal = x.TitularPrincipal,
                TitularSecundario = x.TitularSecundario,
                DniTitularPrincipal = x.DniTitularPrincipal,
                DniTitularSecundario = x.DniTitularSecundario,
                Estado = x.Expediente == null ? null : x.Expediente.Estado,
                VisibleEnConsulta = x.VisibleEnConsulta,
                FechaRegistroUtc = x.FechaRegistroUtc,
                CanEdit = canEdit,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            }).SingleOrDefaultAsync(cancellationToken);

    public async Task<ActaRegistral> CreateActaAsync(ActaEditViewModel model, CancellationToken cancellationToken = default,
        OperationContext? operation = null, string? origen = null)
    {
        await EnsureAvailableKeyAsync(model, null, cancellationToken);
        var acta = new ActaRegistral();
        ApplyActa(model, acta);
        ParticipantesRegistrales.Registrar(acta);
        db.ActasRegistrales.Add(acta);
        var audit = operation is null ? null : CatalogoRegistral.Auditar(db, acta.ActaRegistralId, operation, origen ?? "ACTA_INCORPORADA", null);
        await SaveActaAsync(acta, audit, cancellationToken);
        return acta;
    }

    public async Task<bool> UpdateActaAsync(ActaEditViewModel model, byte[] expectedVersion, CancellationToken cancellationToken = default,
        OperationContext? operation = null)
    {
        if (!model.ActaRegistralId.HasValue)
            return false;
        var acta = await db.ActasRegistrales.Include(x => x.Participantes)
            .SingleOrDefaultAsync(x => x.ActaRegistralId == model.ActaRegistralId.Value, cancellationToken);
        if (acta is null || !acta.RowVersion.SequenceEqual(expectedVersion))
            return false;

        await EnsureAvailableKeyAsync(model, acta.ActaRegistralId, cancellationToken);
        db.Entry(acta).Property(x => x.RowVersion).OriginalValue = expectedVersion;
        ApplyActa(model, acta);
        ParticipantesRegistrales.Registrar(acta);
        var audit = operation is null ? null : CatalogoRegistral.Auditar(db, acta.ActaRegistralId, operation, "ACTA_CORREGIDA", model.Motivo);
        try
        {
            await SaveActaAsync(acta, audit, cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private async Task EnsureAvailableKeyAsync(ActaEditViewModel model, Guid? currentId, CancellationToken cancellationToken)
    {
        if (await RegistryKey.Find(db, model.TipoActa, model.NumeroActa, model.Anio)
            .AnyAsync(acta => !currentId.HasValue || acta.ActaRegistralId != currentId, cancellationToken))
            throw new ActaDuplicadaException();
    }

    private static void ApplyActa(ActaEditViewModel model, ActaRegistral acta)
    {
        acta.TipoActa = model.TipoActa;
        acta.NumeroActa = model.NumeroActa.Trim();
        acta.Anio = model.Anio;
        acta.AnioHecho = model.AnioHecho;
        acta.TitularPrincipal = model.TitularPrincipal.Trim();
        acta.TitularSecundario = string.IsNullOrWhiteSpace(model.TitularSecundario) ? null : model.TitularSecundario.Trim();
        acta.DniTitularPrincipal = RegistryKey.NormalizeOptional(model.DniTitularPrincipal);
        acta.DniTitularSecundario = RegistryKey.NormalizeOptional(model.DniTitularSecundario);
        acta.VisibleEnConsulta = model.VisibleEnConsulta;
    }

    private async Task SaveActaAsync(ActaRegistral acta, AuditoriaLog? audit, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            foreach (var participante in acta.Participantes.ToArray())
            {
                var entry = db.Entry(participante);
                if (entry.State != EntityState.Added)
                    continue;
                var persona = participante.Persona is null ? null : db.Entry(participante.Persona);
                entry.State = EntityState.Detached;
                if (persona?.State == EntityState.Added)
                    persona.State = EntityState.Detached;
            }
            if (audit is not null)
                db.Entry(audit).State = EntityState.Detached;
            db.Entry(acta).State = EntityState.Detached;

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
