using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;

namespace PartidasWeb.Services;

public sealed class CitizenSessionStore(IdentityDbContext db, TimeProvider clock)
{
    internal const string TicketKey = "partidasweb:citizen-session";
    internal static TimeSpan Inactivity(bool municipal) => TimeSpan.FromMinutes(municipal ? 30 : 60);

    public async Task<Guid> CreateAsync(string userId, CancellationToken cancellationToken, bool municipal = false)
    {
        var session = new CitizenSession { Id = Guid.NewGuid(), UserId = userId, LastActivityAt = clock.GetUtcNow(), Municipal = municipal };
        db.CitizenSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    public static Guid? ReadId(AuthenticationProperties? properties) =>
        Guid.TryParseExact(properties?.GetString(TicketKey), "N", out var id) ? id : null;

    public Task<bool> IsActiveAsync(Guid id, string userId, CancellationToken cancellationToken, bool municipal = false) =>
        CheckAsync(id, userId, touch: false, cancellationToken, municipal);

    public Task<bool> RecordActivityAsync(Guid id, string userId, CancellationToken cancellationToken, bool municipal = false) =>
        CheckAsync(id, userId, touch: true, cancellationToken, municipal);

    public async Task<int?> RemainingAsync(Guid id, string userId, bool municipal, CancellationToken ct)
    {
        var activity = await db.CitizenSessions.AsNoTracking()
            .Where(x => x.Id == id && x.UserId == userId && x.Municipal == municipal)
            .Select(x => (DateTimeOffset?)x.LastActivityAt).SingleOrDefaultAsync(ct);
        return activity is { } instant && instant + Inactivity(municipal) > clock.GetUtcNow()
            ? Math.Max(0, (int)Math.Ceiling((instant + Inactivity(municipal) - clock.GetUtcNow()).TotalSeconds)) : null;
    }

    public async Task RevokeAsync(Guid id, string userId, CancellationToken ct)
    {
        var query = db.CitizenSessions.Where(x => x.Id == id && x.UserId == userId);
        if (db.Database.IsRelational())
            await query.ExecuteDeleteAsync(ct);
        else if (await query.SingleOrDefaultAsync(ct) is { } session)
        {
            db.Remove(session);
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task<bool> CheckAsync(Guid id, string userId, bool touch, CancellationToken cancellationToken, bool municipal)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var session = await db.CitizenSessions.AsNoTracking().SingleOrDefaultAsync(
                row => row.Id == id && row.UserId == userId && row.Municipal == municipal, cancellationToken);
            if (session is null)
                return false;

            var now = clock.GetUtcNow();
            var expired = now - session.LastActivityAt >= Inactivity(municipal);
            if (!expired && (!touch || now <= session.LastActivityAt))
                return true;

            // A competing request must still see the same timestamp before it can update or remove this session.
            var entry = db.Attach(session);
            if (expired)
                entry.State = EntityState.Deleted;
            else
                session.LastActivityAt = now;

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return !expired;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Re-read the committed row. A deleted session cannot be inserted by a renewal.
            }
            finally
            {
                entry.State = EntityState.Detached;
            }
        }

        return false;
    }
}
