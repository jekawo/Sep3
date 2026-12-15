using Microsoft.Extensions.Configuration;
using Tagalong.Contracts.Request;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.Trips;
using WebApi.Models.User;
using WebApi.Services;
using WebApi.Services.Interfaces;

namespace WebApi.Tests.Services;

/// <summary>Who can open a trip's key: across invites, passwords and recovery.</summary>
public class KeyFlowTests
{
    private const string Password = "Passw0rd!x";
    private const long Trip = 5;

    private readonly ServerKey serverKey = new(FileCrypto.NewKey());
    private readonly FakeKeys keys = new();
    private readonly AccountKeyService accounts;

    public KeyFlowTests()
    {
        accounts = new AccountKeyService(keys, serverKey);
    }

    private sealed record Session(byte[] PrivateKey) : ICurrentUserKey;

    private TripKeyService As(byte[] privateKey) => new(keys, new Session(privateKey), serverKey);

    private async Task<byte[]> LogIn(long userId) => (await accounts.Unlock(userId, Password)).PrivateKey;

    private byte[] Register(long userId)
    {
        keys.Users[userId] = accounts.Create(Password).Keys;

        return LogIn(userId).Result;
    }

    [Fact]
    public async Task A_directly_invited_user_opens_the_trip_key_without_anyone_else()
    {
        var owner = Register(1);
        var invited = Register(2);
        keys.Members.Add((Trip, 1));
        var tripKey = await As(owner).GetKey(1, Trip);

        await As(owner).ShareWith(1, Trip, [2]);
        keys.Members.Add((Trip, 2));

        Assert.Equal(tripKey, await As(invited).GetKey(2, Trip));
    }

    [Fact]
    public async Task A_user_joining_by_link_opens_the_trip_key_without_anyone_else()
    {
        var owner = Register(1);
        keys.Members.Add((Trip, 1));
        var tripKey = await As(owner).GetKey(1, Trip);
        var onLink = await As(owner).WrapForLink(1, Trip, "the-token");

        var joiner = Register(2);
        var copy = await As(joiner).WrapForNewMember(2, Trip, "the-token", onLink);
        keys.Members.Add((Trip, 2));
        keys.TripKeys[(Trip, 2)] = new TripKey(Trip, 2, copy);

        Assert.Equal(tripKey, await As(joiner).GetKey(2, Trip));
    }

    [Fact]
    public async Task A_member_without_keys_gets_a_copy_that_is_rewrapped_at_login()
    {
        var owner = Register(1);
        keys.Members.Add((Trip, 1));
        keys.Members.Add((Trip, 2));
        var tripKey = await As(owner).GetKey(1, Trip);
        Assert.True(keys.TripKeys[(Trip, 2)].ServerWrapped);

        var first = await accounts.Unlock(2, Password);

        Assert.NotNull(first.RecoveryCode);
        Assert.False(keys.TripKeys[(Trip, 2)].ServerWrapped);
        Assert.Equal(tripKey, await As(first.PrivateKey).GetKey(2, Trip));
        Assert.Null((await accounts.Unlock(2, Password)).RecoveryCode);
    }

    [Fact]
    public async Task Someone_who_is_not_on_the_trip_gets_no_key()
    {
        var owner = Register(1);
        var stranger = Register(2);
        keys.Members.Add((Trip, 1));
        await As(owner).GetKey(1, Trip);

        await Assert.ThrowsAsync<Grpc.Core.RpcException>(() => As(stranger).GetKey(2, Trip));
    }

    private static RevokedSessions NoRevokedSessions() =>
        new(new Microsoft.Extensions.Caching.Memory.MemoryCache(
            new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()), TimeProvider.System);

    [Fact]
    public async Task A_sole_member_who_forgot_the_password_keeps_the_trip_key()
    {
        var (created, code) = accounts.Create(Password);
        keys.Users[1] = created;
        keys.Members.Add((Trip, 1));
        var tripKey = await As(await LogIn(1)).GetKey(1, Trip);
        var users = new FakeUsers(keys);
        var service = new UserService(users, new FakeTokens(), accounts, NoRevokedSessions(), new RecordingFiles());

        var newCode = await service.Recover(new RecoverAccountRequest
        {
            UsernameOrEmail = "alice",
            RecoveryCode = code.ToLowerInvariant(),
            NewPassword = "An0ther!Password"
        });

        Assert.NotNull(newCode);
        Assert.NotEqual(code, newCode);
        var privateKey = (await accounts.Unlock(1, "An0ther!Password")).PrivateKey;
        Assert.Equal(tripKey, await As(privateKey).GetKey(1, Trip));
        Assert.Null(await accounts.OpenWithRecoveryCode(1, code));
    }

    [Fact]
    public async Task A_wrong_recovery_code_changes_nothing()
    {
        keys.Users[1] = accounts.Create(Password).Keys;
        var before = keys.Users[1];
        var users = new FakeUsers(keys);
        var service = new UserService(users, new FakeTokens(), accounts, NoRevokedSessions(), new RecordingFiles());

        var result = await service.Recover(new RecoverAccountRequest
        {
            UsernameOrEmail = "alice",
            RecoveryCode = FileCrypto.NewRecoveryCode(),
            NewPassword = "An0ther!Password"
        });

        Assert.Null(result);
        Assert.Equal(before, keys.Users[1]);
        Assert.Equal(0, users.Updates);
    }

    [Fact]
    public async Task A_refresh_token_carries_the_key_and_an_old_one_without_it_forces_a_login()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "a-test-signing-key-that-is-long-enough-for-hmac",
                ["Jwt:Issuer"] = "issuer",
                ["Jwt:Audience"] = "audience"
            })
            .Build();
        var tokens = new FakeTokens();
        var service = new AuthenticationService(configuration, new FakeUsers(keys), tokens, serverKey, NoRevokedSessions());
        var user = new User { Id = 1, Username = "alice", Email = "a@b.dk", PasswordHash = "", Salt = "" };
        var privateKey = FileCrypto.NewKeyPair().PrivateKey;

        var login = await service.CreateLogin(user, privateKey);
        var refreshed = await service.Refresh(login.RefreshToken);
        var again = await service.Refresh(refreshed!.RefreshToken);

        Assert.NotNull(again);

        var old = RefreshTokenGenerator.Generate();
        await tokens.Create(new StoredRefreshToken(1, RefreshTokenGenerator.Hash(old), DateTime.UtcNow.AddDays(1)));

        Assert.Null(await service.Refresh(old));
    }

    private sealed class FakeUsers(FakeKeys keys) : IUserGateway
    {
        public int Updates { get; private set; }

        private readonly User alice =
            new() { Id = 1, Username = "alice", Email = "a@b.dk", PasswordHash = "", Salt = "" };

        public Task<User?> GetById(long id) => Task.FromResult<User?>(alice);
        public Task<User?> GetByLogin(string usernameOrEmail) => Task.FromResult<User?>(alice);
        public Task Create(UserCreation user) => throw new NotImplementedException();
        public Task<UserDeletion?> Delete(long id) => throw new NotImplementedException();

        public Task<bool> Update(UserUpdate update)
        {
            Updates++;
            var current = keys.Users[update.Id];
            keys.Users[update.Id] = current with
            {
                WrappedPrivateKey = update.WrappedPrivateKey ?? current.WrappedPrivateKey,
                KeySalt = update.KeySalt ?? current.KeySalt,
                RecoveryWrappedPrivateKey = update.RecoveryWrappedPrivateKey ?? current.RecoveryWrappedPrivateKey
            };

            return Task.FromResult(true);
        }
    }

    private sealed class FakeTokens : IRefreshTokenGateway
    {
        private readonly Dictionary<string, StoredRefreshToken> stored = [];

        public Task Create(StoredRefreshToken token)
        {
            stored[token.TokenHash] = token;
            return Task.CompletedTask;
        }

        public Task<StoredRefreshToken?> GetByHash(string tokenHash) =>
            Task.FromResult(stored.GetValueOrDefault(tokenHash));

        public Task<bool> TryMarkAsUsed(string tokenHash)
        {
            stored[tokenHash] = stored[tokenHash] with { Used = true, WrappedPrivateKey = "" };
            return Task.FromResult(true);
        }

        public Task Delete(string tokenHash) => throw new NotImplementedException();
        public Task DeleteAllForUser(long userId) => Task.CompletedTask;
    }

    // Behaves like the data server: only encrypted values pass through it.
    private sealed class FakeKeys : IKeyGateway
    {
        public Dictionary<long, UserKeys> Users { get; } = [];
        public HashSet<(long Trip, long User)> Members { get; } = [];
        public Dictionary<(long Trip, long User), TripKey> TripKeys { get; } = [];

        public Task<UserKeys> GetUserKeys(long userId) =>
            Task.FromResult(Users.GetValueOrDefault(userId, UserKeys.None));

        public Task<UserKeys> SetUserKeysIfNone(long userId, UserKeys keys)
        {
            Users.TryAdd(userId, keys);
            return GetUserKeys(userId);
        }

        public Task<TripKey?> GetTripKey(long tripId, long userId) =>
            Task.FromResult(TripKeys.GetValueOrDefault((tripId, userId)));

        public Task<IReadOnlyList<TripKeyRecipient>> GetRecipients(long tripId) =>
            Task.FromResult<IReadOnlyList<TripKeyRecipient>>(Members
                .Where(member => member.Trip == tripId)
                .Select(member => new TripKeyRecipient(member.User,
                    Users.GetValueOrDefault(member.User, UserKeys.None).PublicKey))
                .ToList());

        public Task<bool> CreateTripKeys(long tripId, IReadOnlyList<TripKey> keys)
        {
            if (TripKeys.Keys.Any(key => key.Trip == tripId))
            {
                return Task.FromResult(false);
            }

            Save(keys);
            return Task.FromResult(true);
        }

        public Task SaveTripKeys(long requestingUserId, IReadOnlyList<TripKey> keys)
        {
            Save(keys);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<TripKey>> GetServerWrapped(long userId) =>
            Task.FromResult<IReadOnlyList<TripKey>>(
                TripKeys.Values.Where(key => key.UserId == userId && key.ServerWrapped).ToList());

        public Task ReplaceServerWrapped(TripKey key)
        {
            TripKeys[(key.TripId, key.UserId)] = key;
            return Task.CompletedTask;
        }

        private void Save(IEnumerable<TripKey> copies)
        {
            foreach (var copy in copies)
            {
                TripKeys[(copy.TripId, copy.UserId)] = copy;
            }
        }
    }
}
