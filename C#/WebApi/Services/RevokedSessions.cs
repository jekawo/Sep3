using Microsoft.Extensions.Caching.Memory;

namespace WebApi.Services;

// Remembers when each user last logged out, so access tokens issued before that are rejected.
// An entry is only needed until those tokens have expired. It is kept in memory, so a restart
// forgets it, and it only works while there is a single API server.
public class RevokedSessions(IMemoryCache cache, TimeProvider time)
{
    public void Revoke(long userId)
    {
        // A token's issue time has whole seconds, so the logout time is rounded down to match.
        // Otherwise, a login in the same second as the logout would be rejected.
        var now = time.GetUtcNow().UtcDateTime;
        var revokedAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));

        cache.Set(Key(userId), revokedAt, Constants.AccessTokenLifetime + Constants.ClockSkew);
    }

    public bool IsRevoked(long userId, DateTime issuedAt) =>
        cache.TryGetValue(Key(userId), out DateTime revokedAt) && issuedAt < revokedAt;

    private static string Key(long userId) => $"revoked-session:{userId}";
}
