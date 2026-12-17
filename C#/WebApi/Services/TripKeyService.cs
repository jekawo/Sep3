using Grpc.Core;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Creates, opens and hands out the key that protects a trip's files.</summary>
public class TripKeyService(IKeyGateway keys, ICurrentUserKey currentUser, ServerKey serverKey) : ITripKeyService
{
    private const string LinkPurpose = "tagalong/invite-key";

    /// <summary>The authenticated data that ties a key copy to its trip and owner.</summary>
    public static string Context(long tripId, long userId) => $"trip-key|{tripId}|{userId}";

    /// <inheritdoc />
    public async Task<byte[]> GetKey(long userId, long tripId)
    {
        if (await keys.GetTripKey(tripId, userId) is { } own)
        {
            return Open(own);
        }

        var recipients = await keys.GetRecipients(tripId);

        if (recipients.All(recipient => recipient.UserId != userId))
        {
            throw new RpcException(new Status(StatusCode.PermissionDenied, "You are not a member of this trip."));
        }

        var tripKey = FileCrypto.NewKey();

        if (await keys.CreateTripKeys(tripId, recipients.Select(r => Wrap(tripKey, tripId, r)).ToList()))
        {
            return tripKey;
        }

        // Another request created the key first.
        return await keys.GetTripKey(tripId, userId) is { } created
            ? Open(created)
            : throw new InvalidOperationException($"User {userId} has no key for trip {tripId}.");
    }

    /// <inheritdoc />
    public async Task ShareWith(long userId, long tripId, IReadOnlyCollection<long> recipientIds)
    {
        var tripKey = await GetKey(userId, tripId);
        var copies = new List<TripKey>();

        foreach (var recipientId in recipientIds)
        {
            var publicKey = (await keys.GetUserKeys(recipientId)).PublicKey;
            copies.Add(Wrap(tripKey, tripId, new TripKeyRecipient(recipientId, publicKey)));
        }

        if (copies.Count > 0)
        {
            await keys.SaveTripKeys(userId, copies);
        }
    }

    /// <inheritdoc />
    public async Task<string> WrapForLink(long userId, long tripId, string token) =>
        Convert.ToBase64String(FileCrypto.Seal(
            FileCrypto.KeyFromSecret(token, LinkPurpose), await GetKey(userId, tripId), LinkContext(tripId)));

    /// <inheritdoc />
    public async Task<string> WrapForNewMember(long userId, long tripId, string token, string wrappedForLink)
    {
        var tripKey = FileCrypto.Open(FileCrypto.KeyFromSecret(token, LinkPurpose),
            Convert.FromBase64String(wrappedForLink), LinkContext(tripId));
        var publicKey = (await keys.GetUserKeys(userId)).PublicKey;

        return Wrap(tripKey, tripId, new TripKeyRecipient(userId, publicKey)).WrappedKey;
    }

    private TripKey Wrap(byte[] tripKey, long tripId, TripKeyRecipient recipient)
    {
        var context = Context(tripId, recipient.UserId);
        var serverWrapped = recipient.PublicKey.Length == 0;

        var wrapped = serverWrapped
            ? FileCrypto.Seal(serverKey.Value, tripKey, context)
            : FileCrypto.WrapFor(Convert.FromBase64String(recipient.PublicKey), tripKey, context);

        return new TripKey(tripId, recipient.UserId, Convert.ToBase64String(wrapped), serverWrapped);
    }

    private byte[] Open(TripKey copy)
    {
        var context = Context(copy.TripId, copy.UserId);
        var wrapped = Convert.FromBase64String(copy.WrappedKey);

        return copy.ServerWrapped
            ? FileCrypto.Open(serverKey.Value, wrapped, context)
            : FileCrypto.Unwrap(currentUser.PrivateKey, wrapped, context);
    }

    private static string LinkContext(long tripId) => $"invite-link|{tripId}";
}
