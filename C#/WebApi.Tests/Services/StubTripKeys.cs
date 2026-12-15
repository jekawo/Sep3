using WebApi.Helpers;
using WebApi.Services.Interfaces;

namespace WebApi.Tests.Services;

// For tests that are not about keys: every call works and returns something plausible.
internal sealed class StubTripKeys : ITripKeyService
{
    private readonly byte[] key = FileCrypto.NewKey();

    public Task<byte[]> GetKey(long userId, long tripId) => Task.FromResult(key);

    public Task ShareWith(long userId, long tripId, IReadOnlyCollection<long> recipientIds) => Task.CompletedTask;

    public Task<string> WrapForLink(long userId, long tripId, string token) => Task.FromResult("wrapped-for-link");

    public Task<string> WrapForNewMember(long userId, long tripId, string token, string wrappedForLink) =>
        Task.FromResult("wrapped-for-member");
}
