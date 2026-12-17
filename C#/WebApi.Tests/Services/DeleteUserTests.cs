using Microsoft.Extensions.Caching.Memory;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.User;
using WebApi.Services;

namespace WebApi.Tests.Services;

/// <summary>Tests for DeleteUser.</summary>
public class DeleteUserTests
{
    private sealed class FakeUsers : IUserGateway
    {
        public User? User { get; set; }
        public List<long> TripIds { get; } = [3, 5];
        public List<string> StoredFileNames { get; } = ["a.bin", "b.bin"];
        public List<long> Deleted { get; } = [];

        public Task<User?> GetById(long id) => Task.FromResult(User?.Id == id ? User : null);

        public Task<UserDeletion?> Delete(long id)
        {
            Deleted.Add(id);
            return Task.FromResult<UserDeletion?>(new UserDeletion(TripIds, StoredFileNames));
        }

        public Task<User?> GetByLogin(string usernameOrEmail) => throw new NotImplementedException();
        public Task Create(UserCreation user) => throw new NotImplementedException();
        public Task<bool> Update(UserUpdate update) => throw new NotImplementedException();
    }

    private readonly FakeUsers users = new();
    private readonly RecordingFiles files = new();
    private readonly RevokedSessions revokedSessions =
        new(new MemoryCache(new MemoryCacheOptions()), TimeProvider.System);

    public DeleteUserTests()
    {
        var (salt, hash) = PasswordHasher.Hash("secret");
        users.User = new User
        {
            Id = 7,
            Username = "kat",
            Email = "kat@example.com",
            Salt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(hash)
        };
    }

    private UserService Service() => new(users, refreshTokens: null!, accountKeys: null!, revokedSessions, files);

    [Fact]
    public async Task Delete_WithTheRightPassword_DeletesRevokesAndReturnsTheTrips()
    {
        var result = await Service().Delete(7, "secret");

        Assert.True(result.Succeeded);
        Assert.Equal([3L, 5L], result.Value);
        Assert.Equal([7L], users.Deleted);
        Assert.Equal(["a.bin", "b.bin"], files.Deleted);
        Assert.True(revokedSessions.IsRevoked(7, DateTime.UtcNow.AddMinutes(-1)));
    }

    [Fact]
    public async Task Delete_WithAWrongPassword_IsForbiddenAndChangesNothing()
    {
        var result = await Service().Delete(7, "wrong");

        Assert.Equal(ServiceStatus.Forbidden, result.Status);
        Assert.Empty(users.Deleted);
        Assert.False(revokedSessions.IsRevoked(7, DateTime.UtcNow.AddMinutes(-1)));
    }

    [Fact]
    public async Task Delete_OfAnUnknownUser_IsNotFound()
    {
        var result = await Service().Delete(8, "secret");

        Assert.Equal(ServiceStatus.NotFound, result.Status);
        Assert.Empty(users.Deleted);
    }
}
