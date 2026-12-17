using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.User;
using WebApi.Services;

namespace WebApi.Tests.Services;

/// <summary>Tests for Logout.</summary>
public class LogoutTests
{
    private sealed class FakeTokens : IRefreshTokenGateway
    {
        public Dictionary<string, StoredRefreshToken> Stored { get; } = new();

        public List<long> DeletedAllFor { get; } = [];
        public List<string> Deleted { get; } = [];

        public Task<StoredRefreshToken?> GetByHash(string tokenHash) =>
            Task.FromResult(Stored.GetValueOrDefault(tokenHash));

        public Task Delete(string tokenHash)
        {
            Deleted.Add(tokenHash);
            return Task.CompletedTask;
        }

        public Task DeleteAllForUser(long userId)
        {
            DeletedAllFor.Add(userId);
            return Task.CompletedTask;
        }

        public Task Create(StoredRefreshToken token) => throw new NotImplementedException();
        public Task<bool> TryMarkAsUsed(string tokenHash) => throw new NotImplementedException();
    }

    private readonly FakeTokens tokens = new();
    private readonly RevokedSessions revokedSessions =
        new(new MemoryCache(new MemoryCacheOptions()), TimeProvider.System);

    private AuthenticationService Service() =>
        new(new ConfigurationBuilder().Build(), users: null!, tokens, new ServerKey(new byte[32]), revokedSessions);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Logout_EndsEverySessionOfTheUser_AndReturnsTheUser(bool alreadyUsed)
    {
        var hash = RefreshTokenGenerator.Hash("secret");
        tokens.Stored[hash] = new StoredRefreshToken(7, hash, DateTime.UtcNow.AddDays(1), alreadyUsed);

        var userId = await Service().Logout("secret");

        Assert.Equal(7, userId);
        Assert.Equal([7L], tokens.DeletedAllFor);
        Assert.True(revokedSessions.IsRevoked(7, DateTime.UtcNow.AddMinutes(-1)));
    }

    [Fact]
    public async Task Logout_WithAnUnknownToken_ChangesNothingAndReturnsNull()
    {
        var userId = await Service().Logout("unknown");

        Assert.Null(userId);
        Assert.Empty(tokens.DeletedAllFor);
        Assert.Empty(tokens.Deleted);
        Assert.False(revokedSessions.IsRevoked(7, DateTime.UtcNow.AddMinutes(-1)));
    }
}
