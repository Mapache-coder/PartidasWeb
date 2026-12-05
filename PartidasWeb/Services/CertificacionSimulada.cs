using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PdfSharp.Pdf.IO;

namespace PartidasWeb.Services;

public sealed record FirmaPendiente(Guid ExpedienteId, string Numero, Guid RevisionPreparacion, Guid RevisionOriginal,
    EstadoEmisionSimulada Estado, Guid? ClaveAprobacion, DateTimeOffset? PlazoUtc = null);
public sealed record ComandoFirma(Guid ExpedienteId, Guid RevisionPreparacion, Guid RevisionOriginal, Guid Clave);
public sealed record ResultadoFirma(string Codigo)
{
    public bool Exito => Codigo == "EMISION_PUBLICADA";
}

public sealed class CertificacionSimulada(AuditoriaDbContext db, IdentityDbContext identity, SolicitudesCiudadanas m03,
    AtencionPagadaService atencion, PrivateRegistryFiles files, PdfEmisionSimulada pdf, CertificacionOptions options, TimeProvider clock,
    AvisosOperativos? avisos = null, DestinatariosHitos? personal = null)
{
    private const int LimitePdfFinal = 32 * 1024 * 1024;

    public async Task AsignarPendientesAsync(Guid correlacion, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(AtencionPagadaService.DispatchLock, ct);
        var autorizados = await Firmantes().ToListAsync(ct);
        var supervisores = avisos is not null && personal is not null
            ? await personal.Personal(PortalPolicies.Administrador, PortalPolicies.SupervisarPlazos).ToListAsync(ct) : [];
        if (autorizados.Count == 0 && supervisores.Count == 0)
            return;
        var cola = from x in db.AtencionesPagadas
            from e in db.EmisionesSimuladas.Where(e => e.ExpedienteId == x.ExpedienteId && e.RevisionPreparacion == x.Revision).DefaultIfEmpty()
            where x.Estado == EstadoAtencionPagada.Preparada && x.Solicitud.Expediente.Estado == EstadoExpediente.Preparacion &&
                x.Solicitud.PagoConfirmadoUtc != null && x.Solicitud.Cupo != null &&
                !x.Solicitud.PagoIncierto && !x.Solicitud.ConciliacionExcepcional &&
                !db.ActasRegistrales.Any(a => a.ActaRegistralId == x.Solicitud.ActaRegistralId && a.Suspendida) &&
                x.OriginalPreparado != null && x.OriginalPreparado.Vigente && x.OriginalPreparado.Apto == true &&
                x.OriginalPreparado.Estado == EstadoOriginal.Verificado &&
                (e == null || e.Estado != EstadoEmisionSimulada.Publicada && e.Estado != EstadoEmisionSimulada.Invalidada &&
                    (!autorizados.Contains(e.FirmanteId) || e.FirmanteId == x.TrabajadorId))
            let puedeAsignar = autorizados.Any(id => id != x.TrabajadorId &&
                (e == null || e.ClaveAprobacion == null ||
                    !db.EmisionesSimuladas.Any(otra => otra.FirmanteId == id && otra.ClaveAprobacion == e.ClaveAprobacion)))
            select new { x.ExpedienteId, x.TrabajadorId, x.Revision, Original = x.OriginalPreparado!.Id,
                OriginalRevision = x.OriginalPreparado.Revision, Emision = e, PuedeAsignar = puedeAsignar, x.Solicitud.PlazoHastaUtc };
        cola = supervisores.Count == 0 ? cola.Where(x => x.PuedeAsignar) : cola.Where(x => x.PuedeAsignar ||
            db.AvisosTramite.Count(a => a.HechoId == x.Revision && a.Tipo == TipoAvisoTramite.FirmaSinRelevo &&
                a.Ambito == AmbitoAvisoTramite.Supervisor && supervisores.Contains(a.DestinatarioId)) < supervisores.Count);
        var pendientes = await cola.OrderBy(x => x.PlazoHastaUtc).ThenBy(x => x.ExpedienteId)
            .Take(50).ToListAsync(ct);
        var cargas = await db.EmisionesSimuladas.Where(x => x.Estado != EstadoEmisionSimulada.Publicada &&
                x.Estado != EstadoEmisionSimulada.Invalidada && x.RevisionPreparacion == x.Atencion.Revision)
            .GroupBy(x => x.FirmanteId).Select(x => new { Id = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, ct);
        var clavesRelevadas = new HashSet<(string, Guid)>();
        foreach (var item in pendientes)
        {
            var candidatos = autorizados.Where(x => !string.Equals(x, item.TrabajadorId, StringComparison.OrdinalIgnoreCase));
            if (item.Emision?.ClaveAprobacion is { } clave)
            {
                var clavesOcupadas = await db.EmisionesSimuladas.Where(e => e.ClaveAprobacion == clave)
                    .Select(e => e.FirmanteId).ToListAsync(ct);
                candidatos = candidatos.Where(x => !clavesOcupadas.Contains(x, StringComparer.OrdinalIgnoreCase) && !clavesRelevadas.Contains((x, clave)));
            }
            var firmante = candidatos.OrderBy(x => cargas.GetValueOrDefault(x)).ThenBy(x => x, StringComparer.Ordinal).FirstOrDefault();
            if (firmante is null)
            {
                await AvisarSinRelevoAsync(item.ExpedienteId, item.Revision, supervisores, correlacion, ct);
                continue;
            }
            if (item.Emision is { } emision)
            {
                var anterior = emision.FirmanteId;
                var motivo = anterior == item.TrabajadorId ? "RELEVO_PREPARADOR" : "RELEVO_FIRMANTE_NO_HABILITADO";
                Auditar(item.ExpedienteId, anterior, correlacion, motivo, ResultadoAuditoria.Exito);
                emision.FirmanteId = firmante;
                emision.Revision = Guid.NewGuid();
                if (emision.ClaveAprobacion is { } aprobacion)
                    clavesRelevadas.Add((firmante, aprobacion));
                Auditar(item.ExpedienteId, firmante, correlacion, "FIRMANTE_RELEVADO", ResultadoAuditoria.Exito);
                cargas[anterior] = cargas.GetValueOrDefault(anterior) - 1;
            }
            else
            {
                db.EmisionesSimuladas.Add(new()
                {
                    ExpedienteId = item.ExpedienteId, RevisionPreparacion = item.Revision,
                    OriginalId = item.Original, RevisionOriginal = item.OriginalRevision, FirmanteId = firmante,
                    CodigoPublico = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant()
                });
                Auditar(item.ExpedienteId, firmante, correlacion, "ASIGNADA", ResultadoAuditoria.Exito);
            }
            cargas[firmante] = cargas.GetValueOrDefault(firmante) + 1;
        }
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
    }

    private async Task AvisarSinRelevoAsync(Guid expediente, Guid revision, List<string> supervisores, Guid correlacion, CancellationToken ct)
    {
        if (avisos is null || supervisores.Count == 0)
            return;
        var avisados = await db.AvisosTramite.Where(x => x.HechoId == revision && x.Tipo == TipoAvisoTramite.FirmaSinRelevo &&
            x.Ambito == AmbitoAvisoTramite.Supervisor).Select(x => x.DestinatarioId).ToListAsync(ct);
        foreach (var supervisor in supervisores.Except(avisados))
            avisos.Registrar(expediente, revision, TipoAvisoTramite.FirmaSinRelevo, supervisor, correlacion, AmbitoAvisoTramite.Supervisor);
    }

    public async Task<List<FirmaPendiente>> BandejaAsync(string actor, CancellationToken ct)
    {
        if (!await Firmantes().AnyAsync(x => x == actor, ct))
            return [];
        return await FirmasPendientes(actor)
            .OrderBy(x => x.Atencion.Solicitud.PlazoHastaUtc).ThenBy(x => x.ExpedienteId)
            .Select(x => new FirmaPendiente(x.ExpedienteId, x.Atencion.Solicitud.Expediente.NumeroExpediente,
                x.RevisionPreparacion, x.RevisionOriginal, x.Estado, x.ClaveAprobacion, x.Atencion.Solicitud.PlazoHastaUtc)).ToListAsync(ct);
    }

    public async Task<int> ContarBandejaAsync(string actor, CancellationToken ct) =>
        await Firmantes().AnyAsync(x => x == actor, ct) ? await FirmasPendientes(actor).CountAsync(ct) : 0;

    internal async Task<List<Guid>> TareasBandejaAsync(string actor, CancellationToken ct) =>
        await Firmantes().AnyAsync(x => x == actor, ct)
            ? await FirmasPendientes(actor).Select(x => x.Id).ToListAsync(ct) : [];

    private IQueryable<EmisionSimulada> FirmasPendientes(string actor) =>
        db.EmisionesSimuladas.AsNoTracking().Where(x => x.FirmanteId == actor &&
                x.Estado != EstadoEmisionSimulada.Publicada && x.Estado != EstadoEmisionSimulada.Invalidada &&
                x.Atencion.Estado == EstadoAtencionPagada.Preparada && x.Atencion.Revision == x.RevisionPreparacion &&
                !db.ActasRegistrales.Any(a => a.ActaRegistralId == x.Atencion.Solicitud.ActaRegistralId && a.Suspendida) &&
                x.Atencion.Solicitud.Expediente.Estado == EstadoExpediente.Preparacion &&
                x.Atencion.TrabajadorId != actor && !x.Atencion.Solicitud.ConciliacionExcepcional && !x.Atencion.Solicitud.PagoIncierto);

    public async Task<Stream?> PrevisualizarAsync(string actor, ComandoFirma comando, Guid correlacion, CancellationToken ct)
    {
        await using var tx = await m03.LockAsync(AtencionPagadaService.DispatchLock, ct);
        var fila = await BuscarAutorizadaAsync(actor, comando, ct);
        Stream? stream = null;
        if (fila is not null && fila.Estado != EstadoEmisionSimulada.Publicada &&
            await RevalidarAsync(fila, correlacion, ct) is { } preparado)
            stream = await AbrirAsync(preparado.ReferenciaPrivada, preparado.Sha256, preparado.Bytes, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
            return stream;
        }
        catch
        {
            if (stream is not null)
                await stream.DisposeAsync();
            throw;
        }
    }

    public async Task<ResultadoFirma> FirmarAsync(string actor, ComandoFirma comando, Guid correlacion, CancellationToken ct)
    {
        if (comando.Clave == Guid.Empty || correlacion == Guid.Empty)
            return new("DATOS_INVALIDOS");
        if (!db.Database.IsRelational())
            return new("ALMACEN_NO_DISPONIBLE");

        foreach (var etapa in new[] { EstadoEmisionSimulada.Reservada, EstadoEmisionSimulada.ArchivoVerificado, EstadoEmisionSimulada.Publicada })
        {
            var resultado = await EjecutarEtapaAsync(actor, comando, correlacion, etapa, ct);
            if (resultado != "CONTINUAR")
                return new(resultado);
        }
        return new("EMISION_PUBLICADA");
    }

    private async Task<string> EjecutarEtapaAsync(string actor, ComandoFirma comando, Guid correlacion, EstadoEmisionSimulada etapa, CancellationToken ct)
    {
        var owner = await db.SolicitudesCiudadanas.AsNoTracking().Where(x => x.ExpedienteId == comando.ExpedienteId)
            .Select(x => x.SolicitanteId).SingleOrDefaultAsync(ct);
        if (owner is null)
            return "RECURSO_NO_DISPONIBLE";
        await using var tx = await m03.LockAsync(AtencionPagadaService.DispatchLock, ct);
        // This matches the lock used by payment, reconciliation and capacity changes.
        await m03.BloquearSolicitanteAsync(owner, ct);
        var fila = await BuscarAutorizadaAsync(actor, comando, ct);
        if (fila is null)
            return "RECURSO_NO_DISPONIBLE";
        if (fila.Estado == EstadoEmisionSimulada.Publicada)
            return "EMISION_PUBLICADA";
        if (fila.ClaveAprobacion is { } clave && clave != comando.Clave)
            return "RECUPERACION_REQUERIDA";
        var url = options.UrlVerificacion(fila.CodigoPublico);
        if (url is null)
            return "URL_PUBLICA_NO_CONFIGURADA";
        var preparado = await RevalidarAsync(fila, correlacion, ct);
        await using var salida = preparado is not null && etapa == EstadoEmisionSimulada.Publicada &&
            fila.Estado == EstadoEmisionSimulada.ArchivoVerificado ? await AbrirFinalAsync(fila, ct) : null;
        var resultado = preparado is null
            ? "PREPARACION_NO_VIGENTE"
            : etapa switch
            {
                EstadoEmisionSimulada.Reservada => await ReservarAsync(fila, actor, comando.Clave, correlacion, ct),
                EstadoEmisionSimulada.ArchivoVerificado => await GuardarArchivoAsync(fila, preparado, url, correlacion, ct),
                _ => salida is null ? "ARCHIVO_NO_DISPONIBLE" : await PublicarAsync(fila, correlacion, ct)
            };

        if (resultado != "CONTINUAR")
            Auditar(fila.ExpedienteId, actor, correlacion, resultado,
                resultado == "ARCHIVO_NO_DISPONIBLE" ? ResultadoAuditoria.Error : ResultadoAuditoria.Rechazo);
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);
        db.ChangeTracker.Clear();
        return resultado;
    }

    private async Task<EmisionSimulada?> BuscarAutorizadaAsync(string actor, ComandoFirma comando, CancellationToken ct)
    {
        if (!await Firmantes().AnyAsync(x => x == actor, ct))
            return null;
        return await db.EmisionesSimuladas.Include(x => x.Atencion).ThenInclude(x => x.Solicitud)
            .SingleOrDefaultAsync(x => x.ExpedienteId == comando.ExpedienteId && x.FirmanteId == actor &&
                x.Atencion.TrabajadorId != actor && x.RevisionPreparacion == comando.RevisionPreparacion &&
                x.RevisionOriginal == comando.RevisionOriginal && x.Estado != EstadoEmisionSimulada.Invalidada &&
                (x.Estado == EstadoEmisionSimulada.Publicada ||
                    (x.Atencion.Solicitud.Expediente.Estado == EstadoExpediente.Preparacion &&
                        !db.ActasRegistrales.Any(a => a.ActaRegistralId == x.Atencion.Solicitud.ActaRegistralId && a.Suspendida))), ct);
    }

    private async Task<DocumentoPreparado?> RevalidarAsync(EmisionSimulada fila, Guid correlacion, CancellationToken ct)
    {
        var documento = await atencion.ObtenerPreparadoAsync(fila.ExpedienteId, ct, correlacion, compartida: true);
        if (documento is not null && documento.RevisionPreparacion == fila.RevisionPreparacion &&
            documento.RevisionOriginal == fila.RevisionOriginal && documento.OriginalId == fila.OriginalId)
            return documento;
        fila.Estado = EstadoEmisionSimulada.Invalidada;
        fila.Revision = Guid.NewGuid();
        return null;
    }

    private async Task<string> ReservarAsync(EmisionSimulada fila, string actor, Guid clave, Guid correlacion, CancellationToken ct)
    {
        if (fila.Estado != EstadoEmisionSimulada.Pendiente)
            return "CONTINUAR";
        if (await db.EmisionesSimuladas.AnyAsync(x => x.Id != fila.Id && x.FirmanteId == actor && x.ClaveAprobacion == clave, ct))
            return "CLAVE_EN_USO";
        var identidadFirmante = await identity.Users.AsNoTracking().Where(x => x.Id == actor)
            .Select(x => new { x.NombreCompleto, x.UserName, x.Email, x.Dni }).SingleAsync(ct);
        var nombre = identidadFirmante.NombreCompleto?.Trim();
        var nombreInstitucional = !string.IsNullOrWhiteSpace(nombre) && !nombre.Any(char.IsControl) &&
            !new[] { identidadFirmante.UserName, identidadFirmante.Email, identidadFirmante.Dni }
                .Any(x => string.Equals(x, nombre, StringComparison.OrdinalIgnoreCase));
        fila.IdentidadFirmantePdf = nombreInstitucional ? nombre :
            $"Identificador institucional {PortalAuditMiddleware.PseudonimoActor(actor)}";
        fila.ClaveAprobacion = clave;
        fila.CorrelacionAprobacion = correlacion;
        fila.AprobadaUtc = clock.GetUtcNow();
        fila.Estado = EstadoEmisionSimulada.Reservada;
        fila.Revision = Guid.NewGuid();
        Auditar(fila.ExpedienteId, actor, correlacion, "APROBACION_SIMULADA", ResultadoAuditoria.Exito);
        return "CONTINUAR";
    }

    private async Task<string> GuardarArchivoAsync(EmisionSimulada fila, DocumentoPreparado preparado, Uri url, Guid correlacion, CancellationToken ct)
    {
        if (fila.Estado == EstadoEmisionSimulada.Pendiente)
            return "APROBACION_NO_DISPONIBLE";
        try
        {
            await using var original = await AbrirAsync(preparado.ReferenciaPrivada, preparado.Sha256, preparado.Bytes, ct);
            if (original is null)
                return "ORIGINAL_NO_RECUPERABLE";
            var constancia = fila.IdentidadFirmantePdf is { } firmante && fila.AprobadaUtc is { } aprobada
                ? new DatosConstanciaPdf(firmante, aprobada, fila.CodigoPublico) : null;
            if (fila.Estado == EstadoEmisionSimulada.ArchivoVerificado)
            {
                await using var previo = await AbrirFinalAsync(fila, ct);
                if (previo is not null && PdfEmisionSimulada.ConservaUnidades(original, previo, constancia is null))
                    return "CONTINUAR";
            }
            await using var final = pdf.Crear(original, url, constancia);
            var reference = Guid.NewGuid();
            var persistido = await files.WriteAsync(reference, final, ct, LimitePdfFinal, durable: true);
            await using var verificado = await files.OpenVerifiedAsync(reference, persistido.Hash, persistido.Bytes, ct, verifyPdfStructure: true);
            fila.ArchivoRef = reference;
            fila.HashFinal = persistido.Hash;
            fila.Bytes = persistido.Bytes;
            fila.Estado = EstadoEmisionSimulada.ArchivoVerificado;
            fila.Revision = Guid.NewGuid();
            return "CONTINUAR";
        }
        catch (UnidadPaginaNoAdmitidaException)
        {
            if (await atencion.ObservarUnidadPaginaAsync(preparado, ct) != OriginalResult.Success)
                return "PREPARACION_NO_VIGENTE";
            await RevalidarAsync(fila, correlacion, ct);
            return "UNIDAD_PAGINA_NO_ADMITIDA";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or PdfReaderException)
        {
            return "ARCHIVO_NO_DISPONIBLE";
        }
    }

    private async Task<string> PublicarAsync(EmisionSimulada fila, Guid correlacion, CancellationToken ct)
    {
        var solicitud = fila.Atencion.Solicitud;
        var ahora = clock.GetUtcNow();
        fila.PublicadaUtc = ahora;
        fila.Estado = EstadoEmisionSimulada.Publicada;
        var aplicado = await m03.AplicarVinculadoAsync(new(fila.ExpedienteId, TipoHechoSolicitud.Publicacion,
            fila.Id, solicitud.OrdenId, ahora, solicitud.Revision, correlacion), ct);
        if (!aplicado.Exito)
        {
            fila.PublicadaUtc = null;
            fila.Estado = EstadoEmisionSimulada.ArchivoVerificado;
            return aplicado.Codigo;
        }
        fila.Revision = Guid.NewGuid();
        Auditar(fila.ExpedienteId, fila.FirmanteId, correlacion, "EMISION_PUBLICADA", ResultadoAuditoria.Exito);
        return "CONTINUAR";
    }

    public async Task<Stream?> DescargarAsync(string propietario, Guid expediente, CancellationToken ct)
    {
        var fila = await db.EmisionesSimuladas.AsNoTracking().SingleOrDefaultAsync(x => x.ExpedienteId == expediente &&
            x.Estado == EstadoEmisionSimulada.Publicada && x.Atencion.Solicitud.SolicitanteId == propietario, ct);
        return fila is null ? null : await AbrirFinalAsync(fila, ct);
    }

    public async Task<bool> VerificarPublicaAsync(string? codigo, CancellationToken ct)
    {
        if (codigo?.Length != 32 || !Guid.TryParseExact(codigo, "N", out _))
            return false;
        var fila = await db.EmisionesSimuladas.AsNoTracking().SingleOrDefaultAsync(x => x.CodigoPublico == codigo.ToLowerInvariant() &&
            x.Estado == EstadoEmisionSimulada.Publicada, ct);
        if (fila is null)
            return false;
        await using var stream = await AbrirFinalAsync(fila, ct);
        return stream is not null;
    }

    private IQueryable<string> Firmantes()
    {
        var ahora = clock.GetUtcNow();
        return from user in identity.Users
            join assigned in identity.UserRoles on user.Id equals assigned.UserId
            join role in identity.Roles on assigned.RoleId equals role.Id
            where role.Name == PortalPolicies.Firmante && !user.MunicipalDeshabilitado && !user.ActivacionMunicipalPendiente &&
                (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= ahora)
                && identity.UserClaims.Any(c => c.UserId == user.Id && c.ClaimType == PortalPolicies.TipoPermiso &&
                    c.ClaimValue == PortalPolicies.FirmarEmisionSimulada)
            select user.Id;
    }

    private Task<Stream?> AbrirFinalAsync(EmisionSimulada fila, CancellationToken ct) =>
        fila.ArchivoRef is { } reference && fila.HashFinal is { } hash && fila.Bytes is { } bytes
            ? AbrirAsync(reference, hash, bytes, ct) : Task.FromResult<Stream?>(null);

    private async Task<Stream?> AbrirAsync(Guid reference, string hash, long bytes, CancellationToken ct)
    {
        try
        {
            return await files.OpenVerifiedAsync(reference, hash, bytes, ct, verifyPdfStructure: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void Auditar(Guid id, string actor, Guid correlacion, string accion, ResultadoAuditoria resultado) =>
        db.AuditoriaLogs.Add(new()
        {
            ExpedienteId = id, ActorId = actor == "M05" ? actor : PortalAuditMiddleware.PseudonimoActor(actor), CorrelationId = correlacion,
            Operacion = "M05.Certificacion", Recurso = "M05", Resultado = resultado, CodigoError = accion, FechaUtc = clock.GetUtcNow()
        });
}
