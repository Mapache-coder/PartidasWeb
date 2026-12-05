using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class ActaDuplicadaException : Exception;

public sealed class MvcWorkflowServices(AuditoriaDbContext db)
{
    public async Task<ResultadoConsultaPublica> ConsultarActaPublicaAsync(ActaSearchViewModel model, CancellationToken cancellationToken = default)
    {
        var actas = RegistryKey.FindByNumber(db, model.TipoActa!.Value, model.NumeroActa)
            .Where(x => x.VisibleEnConsulta);
        actas = model.Criterio == CriterioAnioPublico.Hecho
            ? actas.Where(x => x.AnioHecho == model.Anio)
            : actas.Where(x => x.Anio == model.Anio);
        return (await actas.Take(2).CountAsync(cancellationToken)) switch
        {
            0 => ResultadoConsultaPublica.SinCoincidencia,
            1 => ResultadoConsultaPublica.Coincidencia,
            _ => ResultadoConsultaPublica.Ambigua
        };
    }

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
        ExpedientesLegados(db, ciudadanoId)
            .Where(x => !id.HasValue || x.ExpedienteId == id)
            .OrderByDescending(x => x.FechaActualizacionUtc)
            .Select(x => new ExpedienteSummaryViewModel(x.ExpedienteId, x.NumeroExpediente, x.TipoActa, x.Estado,
                x.FechaActualizacionUtc, null, null, null, null, false, null, null, false, false, null, null, false))
            .ToListAsync(cancellationToken);

    internal static IQueryable<Expediente> ExpedientesLegados(AuditoriaDbContext db, string ciudadanoId) =>
        db.Expedientes.AsNoTracking().Where(x => x.SolicitudCiudadana == null && x.CiudadanoId == ciudadanoId);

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

    public Task<int> ContarMesaPartesAsync(IReadOnlyCollection<Guid> assignedIds, CancellationToken ct) =>
        assignedIds.Count == 0 ? Task.FromResult(0) : AssignedWork(assignedIds).CountAsync(ct);

    internal Task<List<Guid>> TareasMesaPartesAsync(IReadOnlyCollection<Guid> assignedIds, CancellationToken ct) =>
        assignedIds.Count == 0 ? Task.FromResult(new List<Guid>()) :
        AssignedWork(assignedIds).Select(x => x.ExpedienteId).ToListAsync(ct);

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

    internal const int TamanoPaginaCatalogo = 25;

    public Task<List<ActaListItemViewModel>> GetActasAsync(TipoActa? tipo, bool? originalVigente, bool? suspendida,
        CatalogoCursor? cursor, CancellationToken cancellationToken = default, string? numeroActa = null, short? anioInscripcion = null)
    {
        var consulta = db.ActasRegistrales.AsNoTracking()
            .Where(x => !tipo.HasValue || x.TipoActa == tipo)
            .Where(x => !suspendida.HasValue || x.Suspendida == suspendida);
        if (numeroActa is not null)
            consulta = RegistryKey.FilterByNumber(db, consulta, numeroActa);
        if (anioInscripcion.HasValue)
            consulta = consulta.Where(x => x.Anio == anioInscripcion);
        if (originalVigente is { } conOriginal)
            consulta = consulta.Where(x =>
                db.OriginalesDigitales.Any(o => o.ActaRegistralId == x.ActaRegistralId && o.Vigente) == conOriginal);
        if (cursor is not null)
            consulta = consulta.Where(x => x.FechaRegistroUtc < cursor.FechaRegistroUtc ||
                x.FechaRegistroUtc == cursor.FechaRegistroUtc && x.ActaRegistralId.CompareTo(cursor.ActaId) < 0);
        return consulta.OrderByDescending(x => x.FechaRegistroUtc).ThenByDescending(x => x.ActaRegistralId)
            .Select(x => new ActaListItemViewModel(x.ActaRegistralId, x.TipoActa, x.NumeroActa, x.Anio,
                x.TitularPrincipal, x.Suspendida,
                db.OriginalesDigitales.Any(o => o.ActaRegistralId == x.ActaRegistralId && o.Vigente), x.FechaRegistroUtc))
            .Take(TamanoPaginaCatalogo + 1)
            .ToListAsync(cancellationToken);
    }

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
                TitularSecundario = x.TipoActa == TipoActa.Matrimonio ? x.TitularSecundario : null,
                DniTitularPrincipal = x.DniTitularPrincipal,
                DniTitularSecundario = x.TipoActa == TipoActa.Matrimonio ? x.DniTitularSecundario : null,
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
        db.ActasRegistrales.Add(acta);
        ParticipantesRegistrales.Registrar(db, acta);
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
        ParticipantesRegistrales.Registrar(db, acta);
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
        acta.DniTitularPrincipal = RegistryKey.NormalizeOptional(model.DniTitularPrincipal);
        if (model.TipoActa == TipoActa.Matrimonio)
        {
            acta.TitularSecundario = string.IsNullOrWhiteSpace(model.TitularSecundario) ? null : model.TitularSecundario.Trim();
            acta.DniTitularSecundario = RegistryKey.NormalizeOptional(model.DniTitularSecundario);
        }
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
            ParticipantesRegistrales.DescartarGuardado(db, acta, audit);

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
