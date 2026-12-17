using Grpc.Core;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Models.User;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Users' wrapped keys and trip key copies, stored by the data server.</summary>
public class GrpcKeyGateway(Proto.KeyService.KeyServiceClient client) : IKeyGateway
{
    /// <inheritdoc />
    public async Task<UserKeys> GetUserKeys(long userId) =>
        ToModel(await client.GetUserKeysAsync(new Proto.UserKeysRequest { UserId = userId }));

    /// <inheritdoc />
    public async Task<UserKeys> SetUserKeysIfNone(long userId, UserKeys keys) =>
        ToModel(await client.SetUserKeysIfNoneAsync(new Proto.SetUserKeysRequest
        {
            UserId = userId,
            Keys = new Proto.UserKeys
            {
                PublicKey = keys.PublicKey,
                WrappedPrivateKey = keys.WrappedPrivateKey,
                KeySalt = keys.KeySalt,
                RecoveryWrappedPrivateKey = keys.RecoveryWrappedPrivateKey
            }
        }));

    /// <inheritdoc />
    public async Task<TripKey?> GetTripKey(long tripId, long userId)
    {
        try
        {
            return ToModel(await client.GetTripKeyAsync(new Proto.TripKeyRequest { TripId = tripId, UserId = userId }));
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TripKeyRecipient>> GetRecipients(long tripId)
    {
        var response = await client.ListTripKeyRecipientsAsync(
            new Proto.ListTripKeyRecipientsRequest { TripId = tripId });

        return response.Recipients
            .Select(recipient => new TripKeyRecipient(recipient.UserId, recipient.PublicKey))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<bool> CreateTripKeys(long tripId, IReadOnlyList<TripKey> keys)
    {
        var request = new Proto.CreateTripKeysRequest { TripId = tripId };
        request.Keys.AddRange(keys.Select(ToProto));

        return (await client.CreateTripKeysAsync(request)).Created;
    }

    /// <inheritdoc />
    public async Task SaveTripKeys(long requestingUserId, IReadOnlyList<TripKey> keys)
    {
        var request = new Proto.SaveTripKeysRequest { RequestingUserId = requestingUserId };
        request.Keys.AddRange(keys.Select(ToProto));

        await client.SaveTripKeysAsync(request);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TripKey>> GetServerWrapped(long userId)
    {
        var response = await client.ListServerWrappedTripKeysAsync(new Proto.UserKeysRequest { UserId = userId });

        return response.Keys.Select(ToModel).ToList();
    }

    /// <inheritdoc />
    public async Task ReplaceServerWrapped(TripKey key) =>
        await client.ReplaceServerWrappedTripKeyAsync(ToProto(key));

    private static UserKeys ToModel(Proto.UserKeys keys) =>
        new(keys.PublicKey, keys.WrappedPrivateKey, keys.KeySalt, keys.RecoveryWrappedPrivateKey);

    private static TripKey ToModel(Proto.TripKey key) =>
        new(key.TripId, key.UserId, key.WrappedKey, key.ServerWrapped);

    private static Proto.TripKey ToProto(TripKey key) => new()
    {
        TripId = key.TripId,
        UserId = key.UserId,
        WrappedKey = key.WrappedKey,
        ServerWrapped = key.ServerWrapped
    };
}
