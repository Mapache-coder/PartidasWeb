using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class AtencionDigitalOptions
{
    public const string Section = "AtencionDigital";
    public int MaxPdfBytes { get; set; } = PrivateRegistryFiles.UploadLimit;
}

public sealed record AtencionResumen(Guid Id, string Numero, EstadoAtencionPagada Estado, string? Trabajador,
    Guid Revision, DateTimeOffset Pago, DateTimeOffset Vence)
{
    public DateTimeOffset Hito24 => Pago.AddHours(24);
    public DateTimeOffset Hito36 => Pago.AddHours(36);
}

public sealed record RevisionDigital(Guid OriginalId, Guid RevisionOriginal, OriginalDecision Decision, string? Motivo,
    bool Legible, bool Completo, bool Corresponde);

public sealed record DocumentoPreparado(Guid ExpedienteId, Guid ActaId, Guid OriginalId, int Version,
    Guid ReferenciaPrivada, string Sha256, long Bytes, Guid RevisionPreparacion, Guid RevisionOriginal);

public sealed class AtencionPagadaService(AuditoriaDbContext db, IdentityDbContext identity, SolicitudesCiudadanas m03,
    RegistryOriginals originals, PrivateRegistryFiles files, TimeProvider clock, AtencionDigitalOptions options)
{
    internal const string DispatchLock = "M03:DespachoAtencionPagada";

    public async Task<bool> DisponibleAsync(string worker, CancellationToken ct) =>
        await db.DisponibilidadAtencion.AnyAsync(x => x.TrabajadorId == worker && x.Disponible, ct);

    public async Task<bool> CambiarDisponibilidadAsync(string worker, bool disponible, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        if (!await EsTrabajadorAsync(worker, ct))
            return false;
        var item = await db.DisponibilidadAtencion.FindAsync([worker], ct);
        if (item is null)
            db.DisponibilidadAtencion.Add(new() { TrabajadorId = worker, Disponible = disponible });
        else
            item.Disponible = disponible;
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return true;
    }

    public async Task<int> DespacharAsync(Guid correlacion, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        var nuevas = await Pagadas().Where(s => s.Expediente.Estado == EstadoExpediente.Pagada &&
                !db.AtencionesPagadas.Any(x => x.ExpedienteId == s.ExpedienteId))
            .Include(s => s.Expediente).OrderBy(s => s.PlazoHastaUtc).ThenBy(s => s.ExpedienteId).Take(50).ToListAsync(ct);

        foreach (var solicitud in nuevas)
        {
            var tarea = new AtencionPagada { ExpedienteId = solicitud.ExpedienteId, Solicitud = solicitud };
            db.AtencionesPagadas.Add(tarea);
            if (await OriginalAptoAsync(solicitud.ActaRegistralId, ct) is { } original)
                Preparar(tarea, original, "M03", correlacion);
            else
            {
                CambiarEstado(tarea, EstadoAtencionPagada.Cola, EstadoExpediente.ColaTrabajador);
                Registrar(tarea, "EN_COLA", "M03", correlacion);
            }
        }
        await db.SaveChangesAsync(ct);

        var disponibles = await TrabajadoresDisponiblesAsync(ct);
        var cola = await TareasPagadas().Where(x => x.Estado == EstadoAtencionPagada.Cola)
            .Include(x => x.Solicitud).ThenInclude(s => s.Expediente)
            .OrderBy(x => x.Solicitud.PlazoHastaUtc).ThenBy(x => x.ExpedienteId).Take(50).ToListAsync(ct);
        foreach (var tarea in cola)
        {
            if (await OriginalAptoAsync(tarea.Solicitud.ActaRegistralId, ct) is { } apto)
                Preparar(tarea, apto, "M03", correlacion);
        }
        var asignadas = 0;
        if (disponibles.Count > 0)
        {
            var cargas = await TareasPagadas().Where(x => x.Estado == EstadoAtencionPagada.Asignada && x.TrabajadorId != null)
                .GroupBy(x => x.TrabajadorId!).Select(g => new { Id = g.Key, Valor = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Valor, ct);
            var ultimas = await db.HistorialAtencion.Where(x => x.TrabajadorId != null && (x.Operacion == "ASIGNADA" || x.Operacion == "REASIGNADA"))
                .GroupBy(x => x.TrabajadorId!).Select(g => new { Id = g.Key, Fecha = g.Max(x => x.FechaUtc) })
                .ToDictionaryAsync(x => x.Id, x => x.Fecha, ct);
            foreach (var tarea in cola.Where(x => x.Estado == EstadoAtencionPagada.Cola))
            {
                var trabajador = disponibles.OrderBy(x => cargas.GetValueOrDefault(x))
                    .ThenBy(x => ultimas.GetValueOrDefault(x)).ThenBy(x => x, StringComparer.Ordinal).First();
                tarea.TrabajadorId = trabajador;
                CambiarEstado(tarea, EstadoAtencionPagada.Asignada, EstadoExpediente.EnRevision);
                ultimas[trabajador] = Registrar(tarea, "ASIGNADA", "M03", correlacion);
                cargas[trabajador] = cargas.GetValueOrDefault(trabajador) + 1;
                asignadas++;
            }
        }
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return nuevas.Count + asignadas;
    }

    public async Task<List<AtencionResumen>> BandejaAsync(string worker, CancellationToken ct) =>
        await EsTrabajadorAsync(worker, ct)
            ? await Resumen(TareasPagadas().Where(x => x.Estado == EstadoAtencionPagada.Asignada && x.TrabajadorId == worker)
                .OrderBy(x => x.Solicitud.PlazoHastaUtc).ThenBy(x => x.ExpedienteId)).ToListAsync(ct)
            : [];

    public Task<List<AtencionResumen>> SupervisarAsync(CancellationToken ct) =>
        Resumen(TareasPagadas().Where(x => x.Estado != EstadoAtencionPagada.Preparada)
            .OrderBy(x => x.Solicitud.PlazoHastaUtc).ThenBy(x => x.ExpedienteId)).ToListAsync(ct);

    public async Task<(AtencionResumen? Tarea, List<OriginalListItem> Versiones)> DetalleAsync(string worker, Guid id, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        var tarea = await TareaDeTrabajadorAsync(worker, id, ct);
        if (tarea is null)
            return (null, []);
        return (await Resumen(db.AtencionesPagadas.Where(x => x.ExpedienteId == id)).SingleAsync(ct),
            await originals.ListAsync(tarea.Solicitud.ActaRegistralId, ct));
    }

    public async Task<OriginalResult> ReasignarAsync(string admin, Guid id, Guid revision, string? worker, string? motivo,
        Guid correlacion, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(worker) || string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length > 500)
            return OriginalResult.Invalid;
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        if (!await Personal(PortalPolicies.Administrador, PortalPolicies.ReasignarExpediente).AnyAsync(x => x == admin, ct))
            return OriginalResult.Missing;
        var tarea = await TareasPagadas().Include(x => x.Solicitud).ThenInclude(s => s.Expediente).SingleOrDefaultAsync(x => x.ExpedienteId == id, ct);
        if (tarea is null)
            return OriginalResult.Missing;
        if (tarea.Revision != revision || tarea.Estado != EstadoAtencionPagada.Asignada || tarea.TrabajadorId == worker ||
            !await EsTrabajadorAsync(worker, ct) || !await DisponibleAsync(worker, ct))
            return OriginalResult.Conflict;
        tarea.TrabajadorId = worker;
        CambiarEstado(tarea, EstadoAtencionPagada.Asignada, EstadoExpediente.EnRevision);
        Registrar(tarea, "REASIGNADA", admin, correlacion, motivo.Trim());
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return OriginalResult.Success;
    }

    public async Task<(OriginalResult Result, Stream? Content)> DescargarAsync(string worker, Guid id, Guid version, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        var tarea = await TareaDeTrabajadorAsync(worker, id, ct);
        return tarea is null ? (OriginalResult.Missing, null) :
            await originals.DownloadAsync(tarea.Solicitud.ActaRegistralId, version, ct);
    }

    public async Task<OriginalResult> CargarAsync(string worker, Guid id, Guid revision, IFormFile? pdf, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        var tarea = await TareaDeTrabajadorAsync(worker, id, ct);
        if (tarea is null)
            return OriginalResult.Missing;
        if (tarea.Revision != revision)
            return OriginalResult.Conflict;
        if (pdf is null || pdf.Length <= 0 || pdf.Length > options.MaxPdfBytes ||
            !string.Equals(Path.GetExtension(pdf.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            return OriginalResult.Invalid;
        await using var content = pdf.OpenReadStream();
        var result = await originals.UploadAsync(tarea.Solicitud.ActaRegistralId, content, "Atención de expediente", worker, ct,
            options.MaxPdfBytes);
        if (result == OriginalResult.Success && tx is not null)
            await tx.CommitAsync(ct);
        return result;
    }

    public async Task<OriginalResult> RevisarAsync(string worker, Guid id, Guid revision, RevisionDigital decision,
        Guid correlacion, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        var tarea = await TareaDeTrabajadorAsync(worker, id, ct);
        if (tarea is null)
            return OriginalResult.Missing;
        if (tarea.Revision != revision)
            return OriginalResult.Conflict;
        var apto = decision.Decision == OriginalDecision.VerificarApto;
        if ((apto && !(decision.Legible && decision.Completo && decision.Corresponde)) || decision.Motivo?.Length > 500)
            return OriginalResult.Invalid;
        var result = await originals.ReviewAsync(tarea.Solicitud.ActaRegistralId, decision.OriginalId, decision.RevisionOriginal,
            decision.Decision, decision.Motivo, worker, ct);
        if (result != OriginalResult.Success)
            return result;
        if (apto)
        {
            var original = await OriginalAptoAsync(tarea.Solicitud.ActaRegistralId, ct);
            if (original?.Id != decision.OriginalId)
                return OriginalResult.Unavailable;
            Preparar(tarea, original, worker, correlacion);
            await db.SaveChangesAsync(ct);
        }
        if (tx is not null)
            await tx.CommitAsync(ct);
        return OriginalResult.Success;
    }

    public async Task<OriginalResult> PrepararExistenteAsync(string worker, Guid id, Guid revision, Guid correlacion, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(DispatchLock, ct);
        var tarea = await TareaDeTrabajadorAsync(worker, id, ct);
        if (tarea is null)
            return OriginalResult.Missing;
        if (tarea.Revision != revision)
            return OriginalResult.Conflict;
        if (await OriginalAptoAsync(tarea.Solicitud.ActaRegistralId, ct) is not { } original)
            return OriginalResult.Unavailable;
        Preparar(tarea, original, worker, correlacion);
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return OriginalResult.Success;
    }

    public Task<DocumentoPreparado?> ObtenerPreparadoAsync(Guid id, CancellationToken ct, Guid? correlacion = null) =>
        ObtenerPreparadoAsync(id, ct, correlacion, compartida: false);

    internal async Task<DocumentoPreparado?> ObtenerPreparadoAsync(Guid id, CancellationToken ct, Guid? correlacion, bool compartida)
    {
        if (compartida && db.Database.IsRelational() && db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("La revalidación requiere la transacción de atención.");
        var correlation = correlacion.GetValueOrDefault();
        if (correlation == Guid.Empty)
            correlation = Guid.NewGuid();

        await using var tx = compartida ? null : await m03.LockAsync(DispatchLock, ct);
        var tarea = await TareasPagadas().Include(x => x.Solicitud).ThenInclude(x => x.Expediente)
            .Include(x => x.OriginalPreparado)
            .SingleOrDefaultAsync(x => x.ExpedienteId == id && x.Estado == EstadoAtencionPagada.Preparada, ct);
        DocumentoPreparado? documento = null;
        if (tarea is null)
        {
            Auditar(null, "REVALIDACION_PREPARACION", "M03", correlation, ResultadoAuditoria.Rechazo, "PREPARACION_NO_DISPONIBLE");
        }
        else
        {
            var original = tarea.OriginalPreparado;
            var apto = original is not null && original.ActaRegistralId == tarea.Solicitud.ActaRegistralId &&
                original.Vigente && original.Estado == EstadoOriginal.Verificado && original.Apto == true &&
                original.VerificadoPor != null && original.VerificadoUtc != null;
            if (apto && await PdfIntegroAsync(original!, ct))
            {
                documento = new(id, original!.ActaRegistralId, original.Id, original.Version, original.Referencia,
                    original.Hash, original.Bytes, tarea.Revision, original.Revision);
                Auditar(id, "REVALIDACION_PREPARACION", "M03", correlation, ResultadoAuditoria.Exito);
            }
            else
            {
                var motivo = apto ? "PDF_NO_RECUPERABLE_O_ALTERADO" : "ORIGINAL_NO_VIGENTE_O_NO_APTO";
                var anterior = tarea.OriginalPreparadoId;
                tarea.OriginalPreparadoId = null;
                tarea.TrabajadorId = null;
                CambiarEstado(tarea, EstadoAtencionPagada.Cola, EstadoExpediente.ColaTrabajador);
                Registrar(tarea, "PREPARACION_INVALIDADA", "M03", correlation, $"{motivo} {anterior:D}",
                    ResultadoAuditoria.Rechazo, motivo);
            }
        }

        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        return documento;
    }

    private IQueryable<SolicitudCiudadana> Pagadas() =>
        db.SolicitudesCiudadanas.Where(s => s.PagoConfirmadoUtc != null && s.PlazoHastaUtc != null &&
            !s.PagoIncierto && !s.ConciliacionExcepcional && s.Cupo != null &&
            db.OrdenesSatV2.Any(o => o.Id == s.OrdenId && o.ExpedienteId == s.ExpedienteId && o.Estado == EstadoOrdenSatV2.Pagada &&
                o.Cobro != null && o.Cobro.FechaUtc == s.PagoConfirmadoUtc));

    private IQueryable<AtencionPagada> TareasPagadas() =>
        db.AtencionesPagadas.Where(x => Pagadas().Any(s => s.ExpedienteId == x.ExpedienteId &&
            s.Expediente.Estado != EstadoExpediente.NoEmitible && s.Expediente.Estado != EstadoExpediente.EnDevolucion));

    private static IQueryable<AtencionResumen> Resumen(IQueryable<AtencionPagada> query) =>
        query.AsNoTracking().Select(x => new AtencionResumen(x.ExpedienteId, x.Solicitud.Expediente.NumeroExpediente,
            x.Estado, x.TrabajadorId, x.Revision, x.Solicitud.PagoConfirmadoUtc!.Value, x.Solicitud.PlazoHastaUtc!.Value));

    private async Task<AtencionPagada?> TareaDeTrabajadorAsync(string worker, Guid id, CancellationToken ct) =>
        await EsTrabajadorAsync(worker, ct)
            ? await TareasPagadas().Include(x => x.Solicitud).ThenInclude(s => s.Expediente)
                .SingleOrDefaultAsync(x => x.ExpedienteId == id && x.Estado == EstadoAtencionPagada.Asignada && x.TrabajadorId == worker, ct)
            : null;

    public async Task<List<string>> TrabajadoresDisponiblesAsync(CancellationToken ct)
    {
        var available = await db.DisponibilidadAtencion.Where(x => x.Disponible).Select(x => x.TrabajadorId).ToListAsync(ct);
        return await Personal(PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente).Where(x => available.Contains(x)).ToListAsync(ct);
    }

    private Task<bool> EsTrabajadorAsync(string id, CancellationToken ct) =>
        Personal(PortalPolicies.Trabajador, PortalPolicies.AtenderExpediente).AnyAsync(x => x == id, ct);

    private IQueryable<string> Personal(string role, string permiso)
    {
        var now = clock.GetUtcNow();
        return from user in identity.Users
            join assigned in identity.UserRoles on user.Id equals assigned.UserId
            join registered in identity.Roles on assigned.RoleId equals registered.Id
            where registered.Name == role && !user.MunicipalDeshabilitado && !user.ActivacionMunicipalPendiente &&
                (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= now)
                && identity.UserClaims.Any(c => c.UserId == user.Id && c.ClaimType == PortalPolicies.TipoPermiso && c.ClaimValue == permiso)
            select user.Id;
    }

    private async Task<OriginalDigital?> OriginalAptoAsync(Guid acta, CancellationToken ct)
    {
        var original = await db.OriginalesDigitales.SingleOrDefaultAsync(x => x.ActaRegistralId == acta && x.Vigente &&
            x.Estado == EstadoOriginal.Verificado && x.Apto == true && x.VerificadoPor != null && x.VerificadoUtc != null, ct);
        return original is not null && await PdfIntegroAsync(original, ct) ? original : null;
    }

    private async Task<bool> PdfIntegroAsync(OriginalDigital original, CancellationToken ct)
    {
        try
        {
            await using var stream = await files.OpenVerifiedAsync(original.Referencia, original.Hash, original.Bytes, ct,
                verifyPdfStructure: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void Preparar(AtencionPagada tarea, OriginalDigital original, string actor, Guid correlation)
    {
        tarea.OriginalPreparadoId = original.Id;
        CambiarEstado(tarea, EstadoAtencionPagada.Preparada, EstadoExpediente.Preparacion);
        Registrar(tarea, "PREPARADA", actor, correlation, original.Id.ToString("D"));
    }

    private void CambiarEstado(AtencionPagada tarea, EstadoAtencionPagada estado, EstadoExpediente expediente)
    {
        tarea.Estado = estado;
        tarea.Revision = Guid.NewGuid();
        tarea.Solicitud.Expediente.Estado = expediente;
        tarea.Solicitud.Expediente.FechaActualizacionUtc = clock.GetUtcNow();
    }

    private DateTimeOffset Registrar(AtencionPagada tarea, string operacion, string actor, Guid correlation, string? motivo = null,
        ResultadoAuditoria resultado = ResultadoAuditoria.Exito, string? codigo = null)
    {
        var now = clock.GetUtcNow();
        db.HistorialAtencion.Add(new()
        {
            ExpedienteId = tarea.ExpedienteId, TrabajadorId = tarea.TrabajadorId, ActorId = actor,
            Operacion = operacion, Motivo = motivo, Correlacion = correlation, FechaUtc = now
        });
        Auditar(tarea.ExpedienteId, operacion, actor, correlation, resultado, codigo, now);
        return now;
    }

    private void Auditar(Guid? expediente, string operacion, string actor, Guid correlation, ResultadoAuditoria resultado,
        string? codigo = null, DateTimeOffset? now = null) =>
        db.AuditoriaLogs.Add(new()
        {
            ExpedienteId = expediente, Operacion = "M03.Atencion." + operacion, Recurso = "M03",
            Resultado = resultado, CodigoError = codigo, CorrelationId = correlation, FechaUtc = now ?? clock.GetUtcNow(),
            ActorId = actor == "M03" ? actor : PortalAuditMiddleware.PseudonimoActor(actor)
        });
}
