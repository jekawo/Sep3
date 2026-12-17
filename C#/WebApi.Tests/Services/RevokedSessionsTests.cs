using Microsoft.Extensions.Caching.Memory;
using WebApi.Services;

namespace WebApi.Tests.Services;

/// <summary>Tests for RevokedSessions.</summary>
public class RevokedSessionsTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly DateTime LogoutTime = new(2026, 12, 13, 12, 0, 0, 700, DateTimeKind.Utc);
    private static readonly DateTime LogoutSecond = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

    private readonly RevokedSessions sessions =
        new(new MemoryCache(new MemoryCacheOptions()), new FixedTime(LogoutTime));

    [Fact]
    public void WithoutLogout_NoTokenIsRevoked()
    {
        Assert.False(sessions.IsRevoked(7, LogoutSecond.AddMinutes(-5)));
    }

    [Fact]
    public void TokenIssuedBeforeLogout_IsRevoked()
    {
        sessions.Revoke(7);

        Assert.True(sessions.IsRevoked(7, LogoutSecond.AddSeconds(-1)));
    }

    [Fact]
    public void TokenIssuedInTheLogoutSecondOrLater_IsNotRevoked()
    {
        sessions.Revoke(7);

        Assert.False(sessions.IsRevoked(7, LogoutSecond));
        Assert.False(sessions.IsRevoked(7, LogoutSecond.AddSeconds(5)));
    }

    [Fact]
    public void Logout_OnlyRevokesThatUser()
    {
        sessions.Revoke(7);

        Assert.False(sessions.IsRevoked(8, LogoutSecond.AddMinutes(-5)));
    }
}
