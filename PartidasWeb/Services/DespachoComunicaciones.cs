using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class DespachoCorreoTramite(AuditoriaDbContext db, IdentityDbContext identity, SolicitudesCiudadanas m03,
    ICorreoOperativo correo, TimeProvider clock)
{
    private const string Bloqueo = "M06:CorreoTramite";

    public async Task<bool> ProcesarUnoAsync(CancellationToken ct)
    {
        var reserva = Guid.NewGuid();
        CorreoTramite? trabajo;
        await using (var tx = await m03.LockAsync(Bloqueo, ct))
        {
            if (tx is null) return false;
            var ahora = clock.GetUtcNow();
            trabajo = await db.CorreosTramite.Include(x => x.Aviso)
                .Where(x => x.Estado == EstadoCorreoTramite.EnCurso && x.ReservaHastaUtc <= ahora)
                .OrderBy(x => x.ReservaHastaUtc).ThenBy(x => x.AvisoId).FirstOrDefaultAsync(ct);
            if (trabajo is not null)
            {
                var inicio = trabajo.ReservaHastaUtc!.Value.AddMinutes(-1);
                Finalizar(trabajo, IdentityMailResult.Uncertain, ahora, inicio, "RESERVA_VENCIDA");
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                db.ChangeTracker.Clear();
                return true;
            }

            trabajo = await db.CorreosTramite.Include(x => x.Aviso)
                .Where(x => x.Estado == EstadoCorreoTramite.Pendiente && x.ProximoUtc <= ahora)
                .OrderBy(x => x.ProximoUtc).ThenBy(x => x.AvisoId).FirstOrDefaultAsync(ct);
            if (trabajo is null) return false;
            trabajo.Estado = EstadoCorreoTramite.EnCurso;
            trabajo.Reserva = reserva;
            trabajo.ReservaHastaUtc = ahora.AddMinutes(1);
            trabajo.Intentos++;
            Auditar(trabajo, $"INTENTO_{trabajo.Intentos}", ResultadoAuditoria.Pendiente, ahora);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        var aviso = trabajo.Aviso;
        var destino = await identity.Users.AsNoTracking()
            .Where(x => x.Id == aviso.DestinatarioId && x.EmailConfirmed).Select(x => x.Email).SingleOrDefaultAsync(ct);
        var resultado = string.IsNullOrWhiteSpace(destino) ? (IdentityMailResult?)null
            : await correo.EnviarAsync(destino, aviso.Tipo, aviso.Correlacion, ct);

        db.ChangeTracker.Clear();
        await using var cierre = await m03.LockAsync(Bloqueo, ct);
        var vigente = await db.CorreosTramite.Include(x => x.Aviso).SingleOrDefaultAsync(x => x.AvisoId == aviso.Id && x.Reserva == reserva, ct);
        if (vigente is null) return true;
        var final = clock.GetUtcNow();
        if (resultado is { } envio)
            Finalizar(vigente, envio, final, final);
        else
        {
            vigente.Intentos--;
            vigente.Estado = EstadoCorreoTramite.SinDestinatario;
            vigente.Reserva = null;
            vigente.ReservaHastaUtc = null;
            Auditar(vigente, "SIN_DESTINATARIO_CONFIRMADO", ResultadoAuditoria.Rechazo, final);
        }
        await db.SaveChangesAsync(ct);
        await cierre!.CommitAsync(ct);
        db.ChangeTracker.Clear();
        return true;
    }

    private void Finalizar(CorreoTramite trabajo, IdentityMailResult resultado, DateTimeOffset ahora, DateTimeOffset desde,
        string? motivo = null)
    {
        trabajo.Reserva = null;
        trabajo.ReservaHastaUtc = null;
        trabajo.Estado = resultado switch
        {
            IdentityMailResult.Accepted => EstadoCorreoTramite.Aceptado,
            _ when trabajo.Intentos < 3 => EstadoCorreoTramite.Pendiente,
            IdentityMailResult.Failed => EstadoCorreoTramite.FalloDefinitivo,
            _ => EstadoCorreoTramite.InciertoDefinitivo
        };
        if (trabajo.Estado == EstadoCorreoTramite.Pendiente)
            trabajo.ProximoUtc = desde.AddMinutes(trabajo.Intentos == 1 ? 1 : 5);
        var codigo = resultado switch
        {
            IdentityMailResult.Accepted => "SMTP_ACEPTADO",
            IdentityMailResult.Failed => "SMTP_RECHAZADO",
            _ => "SMTP_INCIERTO"
        };
        var categoria = resultado == IdentityMailResult.Accepted ? ResultadoAuditoria.Exito
            : trabajo.Estado == EstadoCorreoTramite.Pendiente ? ResultadoAuditoria.Pendiente : ResultadoAuditoria.Error;
        Auditar(trabajo, motivo ?? codigo, categoria, ahora);
    }

    private void Auditar(CorreoTramite trabajo, string codigo, ResultadoAuditoria resultado, DateTimeOffset ahora) =>
        AvisosOperativos.Auditar(db, trabajo.Aviso, "M06.CorreoTramite", codigo, resultado, ahora);
}

internal sealed class DespachoComunicaciones(IServiceScopeFactory scopes, TimeProvider clock, ILogger<DespachoComunicaciones> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60), clock);
        do
        {
            await RevisarAsync<HitosComunicaciones>((hitos, cancel) => hitos.RevisarAsync(cancel), ct);
            await RevisarAsync<DespachoCorreoTramite>(async (correo, cancel) =>
            {
                for (var i = 0; i < 50 && await correo.ProcesarUnoAsync(cancel); i++) { }
            }, ct);
        } while (await timer.WaitForNextTickAsync(ct));
    }

    private async Task RevisarAsync<T>(Func<T, CancellationToken, Task> procesar, CancellationToken ct) where T : notnull
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await procesar(scope.ServiceProvider.GetRequiredService<T>(), ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("No se completó la revisión de {Proceso}. El trabajo pendiente queda en SQL.", typeof(T).Name);
        }
    }
}
