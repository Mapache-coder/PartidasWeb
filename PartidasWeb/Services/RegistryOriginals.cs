using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public enum OriginalResult { Success, Missing, Invalid, Conflict, Unavailable }
public enum OriginalDecision { VerificarApto, VerificarNoApto, Observar }

public sealed class RegistryOriginals(AuditoriaDbContext db, PrivateRegistryFiles files, TimeProvider clock,
    SolicitudesCiudadanas? solicitudes = null)
{
    public Task<bool> ExistsAsync(Guid acta, CancellationToken cancellation) =>
        db.ActasRegistrales.AnyAsync(x => x.ActaRegistralId == acta, cancellation);

    public Task<List<OriginalListItem>> ListAsync(Guid acta, CancellationToken cancellation) =>
        db.OriginalesDigitales.AsNoTracking().Where(x => x.ActaRegistralId == acta).OrderByDescending(x => x.Version)
            .Select(x => new OriginalListItem(x.Id, x.Version, x.Estado, x.Apto, x.Vigente, x.Revision)).ToListAsync(cancellation);

    public async Task<OriginalResult> UploadAsync(Guid acta, Stream content, string origin, string actor,
        CancellationToken cancellation, int? atencionLimit = null)
    {
        if (!await ExistsAsync(acta, cancellation))
            return OriginalResult.Missing;
        var reference = Guid.NewGuid();
        (string Hash, long Bytes) stored;
        try { stored = await files.WriteAsync(reference, content, cancellation, atencionLimit); }
        catch (InvalidRegistryFileException) { return OriginalResult.Invalid; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return OriginalResult.Unavailable; }

        var version = (await db.OriginalesDigitales.Where(x => x.ActaRegistralId == acta)
            .MaxAsync(x => (int?)x.Version, cancellation) ?? 0) + 1;
        db.OriginalesDigitales.Add(new OriginalDigital
        {
            ActaRegistralId = acta, Version = version, Referencia = reference, Hash = stored.Hash, Bytes = stored.Bytes,
            Origen = origin.Trim(), CargadoPor = actor, CargadoUtc = clock.GetUtcNow(), Estado = EstadoOriginal.Cargado
        });
        try
        {
            await db.SaveChangesAsync(cancellation);
            return OriginalResult.Success;
        }
        catch (DbUpdateException error) when (IsConflict(error))
        {
            // The private object remains unpublished for reconciliation.
            return OriginalResult.Conflict;
        }
    }

    public async Task<(OriginalResult Result, Stream? Content)> DownloadAsync(Guid acta, Guid id, CancellationToken cancellation)
    {
        var row = await db.OriginalesDigitales.AsNoTracking().SingleOrDefaultAsync(
            x => x.ActaRegistralId == acta && x.Id == id, cancellation);
        if (row is null)
            return (OriginalResult.Missing, null);
        try
        {
            return (OriginalResult.Success, await files.OpenVerifiedAsync(row.Referencia, row.Hash, row.Bytes, cancellation));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return (OriginalResult.Unavailable, null);
        }
    }

    public async Task<OriginalResult> ReviewAsync(Guid acta, Guid id, Guid expected, OriginalDecision decision,
        string? reason, string actor, CancellationToken cancellation)
    {
        if (!Enum.IsDefined(decision) || decision != OriginalDecision.VerificarApto && string.IsNullOrWhiteSpace(reason))
            return OriginalResult.Invalid;
        await using var despacho = db.Database.CurrentTransaction is null && solicitudes is not null
            ? await solicitudes.LockAsync(AtencionPagadaService.DispatchLock, cancellation) : null;
        var row = await db.OriginalesDigitales.SingleOrDefaultAsync(
            x => x.ActaRegistralId == acta && x.Id == id, cancellation);
        if (row is null)
            return OriginalResult.Missing;

        var observe = decision == OriginalDecision.Observar;
        if (row.Revision != expected || (observe
            ? row.Estado is not (EstadoOriginal.Cargado or EstadoOriginal.Verificado)
            : row.Estado != EstadoOriginal.Cargado))
            return OriginalResult.Conflict;

        if (!observe && await db.EmisionesSimuladas.AnyAsync(x => x.Atencion.Solicitud.ActaRegistralId == acta &&
            x.OriginalId != id && (x.Estado == EstadoEmisionSimulada.Reservada || x.Estado == EstadoEmisionSimulada.ArchivoVerificado),
            cancellation))
            return OriginalResult.Conflict;

        if (!observe)
        {
            try
            {
                await using var verified = await files.OpenVerifiedAsync(row.Referencia, row.Hash, row.Bytes, cancellation);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return OriginalResult.Unavailable;
            }
        }

        await using var transaction = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellation) : null;
        try
        {
            if (!observe)
            {
                var current = await db.OriginalesDigitales.SingleOrDefaultAsync(
                    x => x.ActaRegistralId == acta && x.Vigente, cancellation);
                if (current is not null)
                {
                    if (current.Version >= row.Version)
                        return OriginalResult.Conflict;
                    current.Vigente = false;
                    current.Estado = EstadoOriginal.Sustituido;
                    current.Revision = Guid.NewGuid();
                    await db.SaveChangesAsync(cancellation);
                }
            }
            row.Vigente = !observe;
            row.Estado = observe ? EstadoOriginal.Observado : EstadoOriginal.Verificado;
            row.Apto = !observe && decision == OriginalDecision.VerificarApto;
            row.Motivo = reason?.Trim();
            row.VerificadoPor = actor;
            row.VerificadoUtc = clock.GetUtcNow();
            row.Revision = Guid.NewGuid();
            await db.SaveChangesAsync(cancellation);
            if (transaction is not null)
                await transaction.CommitAsync(cancellation);
            if (despacho is not null)
                await despacho.CommitAsync(cancellation);
            return OriginalResult.Success;
        }
        catch (Exception error) when (IsConflict(error))
        {
            return OriginalResult.Conflict;
        }
    }

    private static bool IsConflict(Exception error) => error is DbUpdateConcurrencyException
        or DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 or 1205 } }
        or InvalidOperationException { InnerException: DbUpdateException { InnerException: SqlException { Number: 1205 } } };
}
