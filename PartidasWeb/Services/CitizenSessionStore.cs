using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;

namespace PartidasWeb.Services;

public sealed class CitizenSessionStore(IdentityDbContext db, TimeProvider clock)
{
    internal const string TicketKey = "partidasweb:citizen-session";
    private static readonly TimeSpan Inactivity = TimeSpan.FromMinutes(60);

    public async Task<Guid> CreateAsync(string userId, CancellationToken cancellationToken)
    {
        var session = new CitizenSession { Id = Guid.NewGuid(), UserId = userId, LastActivityAt = clock.GetUtcNow() };
        db.CitizenSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    public static Guid? ReadId(AuthenticationProperties? properties) =>
        Guid.TryParseExact(properties?.GetString(TicketKey), "N", out var id) ? id : null;

    public Task<bool> IsActiveAsync(Guid id, string userId, CancellationToken cancellationToken) =>
        CheckAsync(id, userId, touch: false, cancellationToken);

    public Task<bool> RecordActivityAsync(Guid id, string userId, CancellationToken cancellationToken) =>
        CheckAsync(id, userId, touch: true, cancellationToken);

    private async Task<bool> CheckAsync(Guid id, string userId, bool touch, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var session = await db.CitizenSessions.AsNoTracking().SingleOrDefaultAsync(
                row => row.Id == id && row.UserId == userId, cancellationToken);
            if (session is null)
                return false;

            var now = clock.GetUtcNow();
            var expired = now - session.LastActivityAt >= Inactivity;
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
