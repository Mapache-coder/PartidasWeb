using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record PaymentRequest(
    Guid ExpedienteId,
    string IdempotencyKey,
    string OrdenSatRef,
    decimal Importe,
    string Moneda,
    OperationContext Operation);

public sealed class PaymentPersistenceService(AuditoriaDbContext db)
{
    public async Task<PersistenceResult<PagoSat>> CreateOrGetAsync(
        PaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ExpedienteId == Guid.Empty || string.IsNullOrWhiteSpace(request.IdempotencyKey) ||
            string.IsNullOrWhiteSpace(request.OrdenSatRef) || request.Importe <= 0 ||
            string.IsNullOrWhiteSpace(request.Moneda))
        {
            return PersistenceResult<PagoSat>.Fail(PersistenceFailure.Validation, "PAGO_DATOS_INVALIDOS");
        }

        var existing = await db.PagosSat.SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return PersistenceResult<PagoSat>.Success(existing);
        }

        var expedienteExists = await db.Expedientes.AnyAsync(x => x.ExpedienteId == request.ExpedienteId, cancellationToken);
        if (!expedienteExists)
        {
            await WriteAuditAsync(request, null, ResultadoAuditoria.Error, "EXPEDIENTE_NO_ENCONTRADO", cancellationToken);
            return PersistenceResult<PagoSat>.Fail(PersistenceFailure.NotFound, "EXPEDIENTE_NO_ENCONTRADO");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var payment = new PagoSat
        {
            ExpedienteId = request.ExpedienteId,
            IdempotencyKey = request.IdempotencyKey.Trim(),
            OrdenSatRef = request.OrdenSatRef.Trim(),
            Importe = request.Importe,
            Moneda = request.Moneda.Trim().ToUpperInvariant(),
            Estado = EstadoPagoSat.Creada,
            FechaOperacionUtc = DateTimeOffset.UtcNow
        };

        db.PagosSat.Add(payment);
        db.AuditoriaLogs.Add(new AuditoriaLog
        {
            ExpedienteId = request.ExpedienteId,
            CorrelationId = request.Operation.CorrelationId,
            ActorId = request.Operation.ActorId,
            Operacion = "CrearPagoSat",
            Recurso = request.ExpedienteId.ToString(),
            Resultado = ResultadoAuditoria.Exito,
            FechaUtc = DateTimeOffset.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return PersistenceResult<PagoSat>.Success(payment);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            var concurrent = await db.PagosSat.SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            if (concurrent is not null)
            {
                return PersistenceResult<PagoSat>.Success(concurrent);
            }

            throw;
        }
    }

    private async Task WriteAuditAsync(
        PaymentRequest request,
        Guid? expedienteId,
        ResultadoAuditoria result,
        string? errorCode,
        CancellationToken cancellationToken)
    {
        db.AuditoriaLogs.Add(new AuditoriaLog
        {
            ExpedienteId = expedienteId,
            CorrelationId = request.Operation.CorrelationId,
            ActorId = request.Operation.ActorId,
            Operacion = "CrearPagoSat",
            Recurso = request.ExpedienteId.ToString(),
            Resultado = result,
            CodigoError = errorCode,
            FechaUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
