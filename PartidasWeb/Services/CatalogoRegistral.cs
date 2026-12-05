using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class CatalogoRegistral(AuditoriaDbContext db, SolicitudesCiudadanas solicitudes, RegistryCatalogOptions options)
{
    internal static bool DniValido(string? dni) => dni is { Length: 8 } && dni.All(char.IsAsciiDigit);

    internal static string? Validar(ActaEditViewModel acta)
    {
        if (!Enum.IsDefined(acta.TipoActa) || string.IsNullOrWhiteSpace(acta.NumeroActa) || acta.NumeroActa.Length > 40 ||
            acta.NumeroActa.Any(char.IsControl) || acta.Anio is < 1 or > 9999 || acta.AnioHecho is < 1 || acta.AnioHecho > acta.Anio ||
            !NombreValido(acta.TitularPrincipal) || !string.IsNullOrEmpty(acta.DniTitularPrincipal) && !DniValido(acta.DniTitularPrincipal))
            return "Tipo, número, años o datos del titular inválidos.";
        if (acta.TipoActa == TipoActa.Matrimonio)
        {
            if (!NombreValido(acta.TitularSecundario) || !string.IsNullOrEmpty(acta.DniTitularSecundario) &&
                (!DniValido(acta.DniTitularSecundario) || acta.DniTitularPrincipal == acta.DniTitularSecundario))
                return "El matrimonio requiere dos contrayentes con DNI distintos cuando constan.";
        }
        else if (!string.IsNullOrWhiteSpace(acta.TitularSecundario) || !string.IsNullOrWhiteSpace(acta.DniTitularSecundario))
            return "El acta de nacimiento o defunción admite un solo participante.";
        return null;
    }

    private static bool NombreValido(string? nombre) =>
        !string.IsNullOrWhiteSpace(nombre) && nombre.Length <= 200 && !nombre.Any(char.IsControl);

    public async Task<IReadOnlyList<CoincidenciaRegistral>> BuscarAsync(BusquedaRegistral consulta, CancellationToken ct)
    {
        if (!options.FictionalCitizenSearch || consulta.Tipo is not { } tipo ||
            consulta.Dni is not { } dni || !DniValido(dni) || consulta.AnioHecho is not (>= 1 and <= 9999))
            return [];
        return await ActasVisiblesPorDni(tipo, dni).Where(x => x.AnioHecho == consulta.AnioHecho).OrderBy(x => x.Anio)
            .ThenBy(x => x.NumeroActa).ThenBy(x => x.ActaRegistralId).Take(options.CitizenResultLimit)
            .Select(x => new CoincidenciaRegistral(x.ActaRegistralId, x.NumeroActa, x.Anio, x.AnioHecho,
                x.TitularPrincipal, x.TipoActa == TipoActa.Matrimonio ? x.TitularSecundario : null, x.RowVersion, null)).ToListAsync(ct);
    }

    // null indica ausencia visible; false, coincidencia sin año para continuar la solicitud.
    public Task<bool?> ConsultarRapidaAsync(TipoActa tipo, string dni, CancellationToken ct) =>
        options.FictionalCitizenSearch && Enum.IsDefined(tipo) && DniValido(dni)
            ? ActasVisiblesPorDni(tipo, dni).Select(x => (bool?)x.AnioHecho.HasValue)
                .OrderByDescending(elegible => elegible).FirstOrDefaultAsync(ct)
            : Task.FromResult<bool?>(null);

    private IQueryable<ActaRegistral> ActasVisiblesPorDni(TipoActa tipo, string dni) =>
        db.ActasRegistrales.AsNoTracking().Where(x => x.TipoActa == tipo && x.VisibleEnConsulta && !x.Suspendida &&
                x.Participantes.Any(p => p.Dni == dni && p.Rol != RolParticipanteRegistral.Historico &&
                    (p.Posicion == 1 || x.TipoActa == TipoActa.Matrimonio) &&
                    !x.Participantes.Any(next => next.Posicion == p.Posicion && next.Revision > p.Revision)));

    public Task<ResumenActaSolicitable?> SeleccionarAsync(Guid id, CancellationToken ct) =>
        db.ActasRegistrales.AsNoTracking().Where(x => x.ActaRegistralId == id && x.VisibleEnConsulta && !x.Suspendida)
            .Select(x => new ResumenActaSolicitable(x.ActaRegistralId, x.TipoActa, x.NumeroActa, x.Anio, x.AnioHecho,
                x.TitularPrincipal, x.TipoActa == TipoActa.Matrimonio ? x.TitularSecundario : null, x.RowVersion)).SingleOrDefaultAsync(ct);

    public async Task<bool> CambiarSuspensionAsync(Guid id, byte[] version, bool suspender, string motivo,
        OperationContext operation, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
            return false;
        await using var tx = await solicitudes.LockAsync(AtencionPagadaService.DispatchLock, ct);
        await solicitudes.BloquearActaAsync(id, ct);
        var acta = await db.ActasRegistrales.SingleOrDefaultAsync(x => x.ActaRegistralId == id, ct);
        if (acta is null || !acta.RowVersion.SequenceEqual(version))
            return false;
        if (acta.Suspendida == suspender)
            return true;
        acta.Suspendida = suspender;
        acta.MotivoSuspension = suspender ? motivo.Trim() : null;
        Auditar(db, id, operation, suspender ? "ACTA_SUSPENDIDA" : "ACTA_REHABILITADA", motivo);
        if (suspender)
        {
            // This transaction owns the act and dispatch locks. The suspension is still pending in EF.
            var afectados = await ExpedientesPagadosConCupo(db).Where(x => x.ActaRegistralId == id)
                .Select(x => x.ExpedienteId).ToListAsync(ct);
            foreach (var expediente in afectados)
                Auditar(db, id, operation, "REVISION_REGISTRAL_PENDIENTE", null, expediente);
        }
        try
        {
            await db.SaveChangesAsync(ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private static IQueryable<SolicitudCiudadana> ExpedientesPagadosConCupo(AuditoriaDbContext db) =>
        db.SolicitudesCiudadanas.AsNoTracking().Where(x => x.PagoConfirmadoUtc != null && x.Cupo != null);

    internal static IQueryable<SolicitudCiudadana> RevisionRegistral(AuditoriaDbContext db) =>
        ExpedientesPagadosConCupo(db).Where(x => db.ActasRegistrales.Any(a => a.ActaRegistralId == x.ActaRegistralId && a.Suspendida));

    public Task<List<Guid>> ExpedientesEnRevisionAsync(Guid acta, CancellationToken ct) =>
        RevisionRegistral(db).Where(x => x.ActaRegistralId == acta).OrderBy(x => x.PlazoHastaUtc).ThenBy(x => x.ExpedienteId)
            .Select(x => x.ExpedienteId).ToListAsync(ct);

    internal static AuditoriaLog Auditar(AuditoriaDbContext db, Guid acta, OperationContext operation, string accion, string? motivo, Guid? expediente = null) =>
        db.AuditoriaLogs.Add(new AuditoriaLog
        {
            FechaUtc = DateTimeOffset.UtcNow, Recurso = $"ActaRegistral:{acta:N}", ExpedienteId = expediente,
            CorrelationId = operation.CorrelationId, ActorId = PortalAuditMiddleware.PseudonimoActor(operation.ActorId),
            Operacion = accion switch
            {
                "ACTA_INCORPORADA" => "RegistroCivil.Create",
                "ACTA_CORREGIDA" => "RegistroCivil.Edit",
                _ => "RegistroCivil.Catalogo"
            },
            CodigoError = accion, Resultado = ResultadoAuditoria.Exito,
            DetalleHash = motivo is null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(motivo.Trim())))
        }).Entity;
}
