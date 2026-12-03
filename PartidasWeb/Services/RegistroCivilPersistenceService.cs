using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record OperationContext(Guid CorrelationId, string? ActorId);

public sealed class RegistroCivilPersistenceService(AuditoriaDbContext db)
{
    private static readonly IReadOnlyDictionary<EstadoExpediente, EstadoExpediente[]> AllowedTransitions =
        new Dictionary<EstadoExpediente, EstadoExpediente[]>
        {
            [EstadoExpediente.Borrador] = [EstadoExpediente.PendientePago, EstadoExpediente.EnRevision],
            [EstadoExpediente.PendientePago] = [EstadoExpediente.EnRevision, EstadoExpediente.Subsanacion],
            [EstadoExpediente.EnRevision] = [EstadoExpediente.Subsanacion, EstadoExpediente.Firmado],
            [EstadoExpediente.Subsanacion] = [EstadoExpediente.EnRevision],
            [EstadoExpediente.Firmado] = [EstadoExpediente.Entregado],
            [EstadoExpediente.Entregado] = []
        };

    public async Task<PersistenceResult<ActaRegistral>> AddActaAsync(
        ActaRegistral acta,
        OperationContext operation,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateActa(acta);
        if (validation is not null)
        {
            await WriteAuditOutsideTransactionAsync(acta.ExpedienteId, operation, "AgregarActa", ResultadoAuditoria.Rechazo, validation, cancellationToken);
            return PersistenceResult<ActaRegistral>.Fail(PersistenceFailure.Validation, validation);
        }

        if (acta.ExpedienteId is { } expedienteId &&
            !await db.Expedientes.AnyAsync(x => x.ExpedienteId == expedienteId, cancellationToken))
        {
            await WriteAuditOutsideTransactionAsync(null, operation, "AgregarActa", ResultadoAuditoria.Error, "EXPEDIENTE_NO_ENCONTRADO", cancellationToken);
            return PersistenceResult<ActaRegistral>.Fail(PersistenceFailure.NotFound, "EXPEDIENTE_NO_ENCONTRADO");
        }

        acta.NumeroActa = acta.NumeroActa.Trim();
        acta.TitularPrincipal = NormalizeName(acta.TitularPrincipal);
        acta.TitularSecundario = NormalizeNullableName(acta.TitularSecundario);
        acta.DniTitularPrincipal = NormalizeNullable(acta.DniTitularPrincipal);
        acta.DniTitularSecundario = NormalizeNullable(acta.DniTitularSecundario);

        var warnings = await RegistryKey.HasPotentialMatchAsync(db, acta, cancellationToken)
            ? new[] { "COINCIDENCIA_TITULAR_REVISAR" } : null;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            ParticipantesRegistrales.Registrar(acta);
            db.ActasRegistrales.Add(acta);
            db.AuditoriaLogs.Add(CreateAudit(acta.ExpedienteId, operation, "AgregarActa", ResultadoAuditoria.Exito, null));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return PersistenceResult<ActaRegistral>.Success(acta, warnings);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            DetachPendingChanges();
            await WriteAuditOutsideTransactionAsync(acta.ExpedienteId, operation, "AgregarActa", ResultadoAuditoria.Error, "CONFLICTO_CONCURRENCIA", cancellationToken);
            return PersistenceResult<ActaRegistral>.Fail(PersistenceFailure.Concurrency, "CONFLICTO_CONCURRENCIA");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            DetachPendingChanges();
            if (await IsDuplicateActaAsync(acta, cancellationToken))
            {
                await WriteAuditOutsideTransactionAsync(acta.ExpedienteId, operation, "AgregarActa", ResultadoAuditoria.Rechazo, "ACTA_DUPLICADA", cancellationToken);
                return PersistenceResult<ActaRegistral>.Fail(PersistenceFailure.Duplicate, "ACTA_DUPLICADA");
            }

            throw;
        }
    }

    public async Task<PersistenceResult<Expediente>> TransitionExpedienteAsync(
        Guid expedienteId,
        EstadoExpediente newState,
        OperationContext operation,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default)
    {
        var expediente = await db.Expedientes.SingleOrDefaultAsync(
            x => x.ExpedienteId == expedienteId && x.SolicitudCiudadana == null, cancellationToken);
        if (expediente is null)
        {
            return PersistenceResult<Expediente>.Fail(PersistenceFailure.NotFound, "EXPEDIENTE_NO_ENCONTRADO");
        }

        if (expectedRowVersion is not null && !expediente.RowVersion.SequenceEqual(expectedRowVersion))
        {
            await WriteAuditOutsideTransactionAsync(expedienteId, operation, "TransicionarExpediente", ResultadoAuditoria.Error, "CONFLICTO_CONCURRENCIA", cancellationToken);
            return PersistenceResult<Expediente>.Fail(PersistenceFailure.Concurrency, "CONFLICTO_CONCURRENCIA");
        }

        if (!AllowedTransitions.TryGetValue(expediente.Estado, out var allowed) || !allowed.Contains(newState))
        {
            await WriteAuditOutsideTransactionAsync(expedienteId, operation, "TransicionarExpediente", ResultadoAuditoria.Rechazo, "TRANSICION_NO_PERMITIDA", cancellationToken);
            return PersistenceResult<Expediente>.Fail(PersistenceFailure.InvalidTransition, "TRANSICION_NO_PERMITIDA");
        }

        expediente.Estado = newState;
        expediente.FechaActualizacionUtc = DateTimeOffset.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            db.AuditoriaLogs.Add(CreateAudit(expedienteId, operation, "TransicionarExpediente", ResultadoAuditoria.Exito, null));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return PersistenceResult<Expediente>.Success(expediente);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return PersistenceResult<Expediente>.Fail(PersistenceFailure.Concurrency, "CONFLICTO_CONCURRENCIA");
        }
    }

    private async Task<bool> IsDuplicateActaAsync(ActaRegistral acta, CancellationToken cancellationToken) =>
        await RegistryKey.Find(db, acta.TipoActa, acta.NumeroActa, acta.Anio)
            .AnyAsync(x => x.ActaRegistralId != acta.ActaRegistralId, cancellationToken);

    private async Task WriteAuditOutsideTransactionAsync(
        Guid? expedienteId,
        OperationContext operation,
        string operationName,
        ResultadoAuditoria result,
        string errorCode,
        CancellationToken cancellationToken)
    {
        db.AuditoriaLogs.Add(CreateAudit(expedienteId, operation, operationName, result, errorCode));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static AuditoriaLog CreateAudit(Guid? expedienteId, OperationContext operation, string operationName, ResultadoAuditoria result, string? errorCode) =>
        new()
        {
            ExpedienteId = expedienteId,
            CorrelationId = operation.CorrelationId,
            ActorId = NormalizeNullable(operation.ActorId),
            Operacion = operationName,
            Recurso = expedienteId?.ToString() ?? "RegistroCivil",
            Resultado = result,
            CodigoError = errorCode,
            FechaUtc = DateTimeOffset.UtcNow
        };

    private static string? ValidateActa(ActaRegistral acta)
    {
        if (acta.ExpedienteId == Guid.Empty || string.IsNullOrWhiteSpace(acta.NumeroActa) ||
            string.IsNullOrWhiteSpace(acta.TitularPrincipal) || acta.Anio is < 1900 or > 9999 ||
            (string.IsNullOrWhiteSpace(acta.DocumentoFuenteHash) != string.IsNullOrWhiteSpace(acta.DocumentoFuenteRef)))
        {
            return "ACTA_DATOS_INVALIDOS";
        }

        if (acta.OcrConfianza is < 0 or > 1)
        {
            return "OCR_CONFIANZA_INVALIDA";
        }

        return null;
    }

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static string NormalizeName(string value) => string.Join(' ', value.Trim().ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    private static string? NormalizeNullableName(string? value) => string.IsNullOrWhiteSpace(value) ? null : NormalizeName(value);
    private static string? NormalizeNullable(string? value) => string.IsNullOrWhiteSpace(value) ? null : Normalize(value);

    private void DetachPendingChanges()
    {
        foreach (var entry in db.ChangeTracker.Entries().Where(x => x.State is EntityState.Added or EntityState.Modified))
        {
            entry.State = EntityState.Detached;
        }
    }
}
