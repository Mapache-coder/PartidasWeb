using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class CitizenAccountChanges(IdentityDbContext db, UserManager<ApplicationUser> users, TimeProvider clock,
    IDataProtectionProvider protection, IOptions<IdentityMailOptions> options, IIdentityMail mail, PortalAuditWriter audit)
{
    private const IdentityChallengePurpose Purpose = IdentityChallengePurpose.ChangeEmail;
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan PasswordBlock = TimeSpan.FromMinutes(15);
    private const int PasswordAttempts = 5;
    private readonly IDataProtector envelopes = protection.CreateProtector("MiPartida.V2.ChangeEmail.Link");
    private readonly IDataProtector addresses = protection.CreateProtector("MiPartida.V2.ChangeEmail.Address");

    public async Task<string> StartEmailAsync(string userId, string email, string password, Guid sessionId,
        string relativePath, Guid correlation, CancellationToken ct)
    {
        if (!options.Value.Enabled || !db.Database.IsRelational() ||
            !MailAddress.TryCreate(email, out var address) || address.Address != email || email.Length > 256)
            return "CAMBIO_NO_DISPONIBLE";
        string link;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await LockAsync(db, "M01:Cuenta:" + userId, ct);
            var user = await CurrentAsync(userId, sessionId, ct);
            if (user is null) return "CAMBIO_NO_DISPONIBLE";
            var now = clock.GetUtcNow();
            var row = await db.IdentityChallenges.SingleOrDefaultAsync(x => x.UserId == userId && x.Purpose == Purpose, ct);
            if (row is { BlockedUntil: { } blocked } && now < blocked) return "CAMBIO_BLOQUEADO";
            if (row is null)
            {
                row = new() { UserId = userId, Purpose = Purpose, FlowId = Guid.NewGuid(), Revision = Guid.NewGuid(),
                    SecurityStamp = user.SecurityStamp!, NormalizedEmail = user.NormalizedEmail!, Consumed = true,
                    AttemptsRemaining = PasswordAttempts };
                db.IdentityChallenges.Add(row);
            }
            if (row.BlockedUntil is not null)
            {
                row.BlockedUntil = null;
                row.AttemptsRemaining = PasswordAttempts;
            }
            if (!await users.CheckPasswordAsync(user, password))
            {
                if (--row.AttemptsRemaining == 0)
                    row.BlockedUntil = now + PasswordBlock;
                row.Revision = Guid.NewGuid();
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return row.BlockedUntil.HasValue ? "CAMBIO_BLOQUEADO" : "CAMBIO_RECHAZADO";
            }
            var normalized = users.NormalizeEmail(email)!;
            if (await db.Users.AnyAsync(x => x.NormalizedEmail == normalized, ct))
                return "CAMBIO_RECHAZADO";
            var fifteen = now.AddMinutes(-15);
            var hour = now.AddHours(-1);
            var history = await db.CitizenEmailDispatches.Where(x => x.UserId == userId && x.CreatedUtc > hour &&
                x.PreviousAddressProtected == null && x.Attempts == 0).Select(x => x.CreatedUtc).ToListAsync(ct);
            if (history.Count >= 10 || history.Count(x => x > fifteen) >= 3 ||
                history.Any(x => now - x < TimeSpan.FromSeconds(60)))
                return "LIMITE_ENVIO";

            row.FlowId = Guid.NewGuid();
            row.Revision = Guid.NewGuid();
            row.SecurityStamp = user.SecurityStamp!;
            row.NormalizedEmail = normalized;
            row.ProtectedCode = addresses.Protect(email);
            row.ExpiresAt = now + Lifetime;
            row.SentAt = now;
            row.AttemptsRemaining = PasswordAttempts;
            row.Consumed = false;
            var token = await users.GenerateChangeEmailTokenAsync(user, email);
            link = new UriBuilder(new Uri(new Uri(options.Value.PublicOrigin), relativePath))
                { Fragment = "token=" + envelopes.Protect($"{row.FlowId:N}\n{token}") }.Uri.AbsoluteUri;
            db.CitizenEmailDispatches.Add(new() { UserId = userId, CreatedUtc = now, Correlation = correlation });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        return await mail.SendAsync(email, Purpose, link, correlation, ct) switch
        {
            IdentityMailResult.Accepted => "ENLACE_ENVIADO",
            IdentityMailResult.Uncertain => "ENVIO_INCIERTO",
            _ => "ENVIO_FALLIDO"
        };
    }

    public async Task<bool> ConfirmEmailAsync(string userId, Guid sessionId, string envelope, Guid correlation, CancellationToken ct)
    {
        if (!db.Database.IsRelational() || !options.Value.Enabled || envelope.Length is 0 or > 4096 ||
            Unprotect(envelopes, envelope)?.Split('\n', 2) is not { Length: 2 } token ||
            !Guid.TryParseExact(token[0], "N", out var flow)) return false;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(db, "M01:Cuenta:" + userId, ct);
        var user = await CurrentAsync(userId, sessionId, ct);
        var row = await db.IdentityChallenges.SingleOrDefaultAsync(x => x.UserId == userId && x.Purpose == Purpose && x.FlowId == flow, ct);
        var now = clock.GetUtcNow();
        if (user?.Email is not { } anterior || row is null || row.Consumed || row.ExpiresAt <= now ||
            row.BlockedUntil > now || row.SecurityStamp != user.SecurityStamp || row.ProtectedCode is not { } protectedEmail ||
            Unprotect(addresses, protectedEmail) is not { } email ||
            await db.Users.AnyAsync(x => x.NormalizedEmail == row.NormalizedEmail, ct))
            return false;

        try
        {
            if (!(await users.ChangeEmailAsync(user, email, token[1])).Succeeded)
                return false;
            await RevokeCredentialsAsync(userId, ct);
            db.CitizenEmailDispatches.Add(new() { UserId = userId, CreatedUtc = now, Correlation = correlation,
                PreviousAddressProtected = addresses.Protect(anterior), NextAttemptUtc = now });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateException error) when (error is DbUpdateConcurrencyException ||
            error.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            return false;
        }
    }

    public async Task<IdentityResult> ChangePasswordAsync(string userId, Guid sessionId, string current, string replacement,
        CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return IdentityResult.Failed();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(db, "M01:Cuenta:" + userId, ct);
        var user = await CurrentAsync(userId, sessionId, ct);
        if (user is null) return IdentityResult.Failed();
        var result = await users.ChangePasswordAsync(user, current, replacement);
        if (!result.Succeeded) return result;
        await RevokeCredentialsAsync(userId, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task<ApplicationUser?> CurrentAsync(string userId, Guid sessionId, CancellationToken ct)
    {
        var cutoff = clock.GetUtcNow() - CitizenSessionStore.Inactivity(false);
        if (!await db.CitizenSessions.AnyAsync(x => x.Id == sessionId && x.UserId == userId && !x.Municipal && x.LastActivityAt > cutoff, ct))
            return null;
        var user = await users.FindByIdAsync(userId);
        return user is not null && CitizenIdentity.CanUseCitizenAccount(user) && !await users.IsLockedOutAsync(user) &&
            await users.IsInRoleAsync(user, ApplicationRoles.Ciudadano) ? user : null;
    }

    private async Task RevokeCredentialsAsync(string userId, CancellationToken ct)
    {
        await db.CitizenSessions.Where(x => x.UserId == userId).ExecuteDeleteAsync(ct);
        // Preserve account-wide limits even when password or email changes.
        await db.IdentityChallenges.Where(x => x.UserId == userId && x.Purpose == Purpose)
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.Consumed, true).SetProperty(y => y.ProtectedCode, (string?)null)
                .SetProperty(y => y.Revision, Guid.NewGuid()), ct);
        await db.IdentityChallenges.Where(x => x.UserId == userId && x.Purpose != Purpose).ExecuteDeleteAsync(ct);
    }

    public async Task<bool> NotifyPreviousAsync(CancellationToken ct)
    {
        if (!options.Value.Enabled || !db.Database.IsRelational()) return false;
        var lease = Guid.NewGuid();
        CitizenEmailDispatch? job;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            await LockAsync(db, "M01:AvisoCorreo", ct);
            var now = clock.GetUtcNow();
            job = await db.CitizenEmailDispatches.Where(x => x.NextAttemptUtc <= now && x.PreviousAddressProtected != null)
                .OrderBy(x => x.NextAttemptUtc).ThenBy(x => x.Id).FirstOrDefaultAsync(ct);
            if (job is null) return false;
            if (job.Attempts >= 3)
            {
                job.NextAttemptUtc = null;
                job.PreviousAddressProtected = null;
                job.Lease = null;
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return true;
            }
            job.Attempts++;
            job.Lease = lease;
            job.NextAttemptUtc = now.AddMinutes(1);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        var address = Unprotect(addresses, job.PreviousAddressProtected!);
        var result = address is null ? IdentityMailResult.Failed : await mail.SendAsync(address,
            IdentityChallengePurpose.EmailChanged,
            "Se cambió el correo de tu cuenta de MiPartida Digital. Si no reconoces este cambio, comunícate con el soporte del portal.",
            job.Correlation, ct);
        db.ChangeTracker.Clear();
        await using var close = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(db, "M01:AvisoCorreo", ct);
        var current = await db.CitizenEmailDispatches.SingleOrDefaultAsync(x => x.Id == job.Id && x.Lease == lease, ct);
        if (current is null) return true;
        var retry = result != IdentityMailResult.Accepted && current.Attempts < 3;
        current.Lease = null;
        current.NextAttemptUtc = retry ? clock.GetUtcNow().AddMinutes(current.Attempts == 1 ? 1 : 5) : null;
        if (!retry) current.PreviousAddressProtected = null;
        await db.SaveChangesAsync(ct);
        await close.CommitAsync(ct);
        var outcome = result switch
        {
            IdentityMailResult.Accepted => (ResultadoAuditoria.Exito, "SMTP_ACEPTADO"),
            _ when retry => (ResultadoAuditoria.Pendiente, "SMTP_REINTENTO_PENDIENTE"),
            _ => (ResultadoAuditoria.Error, "SMTP_FALLO_DEFINITIVO")
        };
        await audit.SaveAsync([PortalAuditWriter.MailEntry(job.Correlation, "EmailChanged", outcome)]);
        return true;
    }

    internal static Task<int> LockAsync(IdentityDbContext db, string name, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {name}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 51075, 'Bloqueo de identidad no disponible.', 1;
            """, ct);

    internal static string? Unprotect(IDataProtector protector, string value)
    {
        try { return protector.Unprotect(value); }
        catch (CryptographicException) { return null; }
    }
}
