using WebApi.Models.Trips;
using WebApi.Models.User;

namespace WebApi.Gateways.Interfaces;

/// <summary>Stores keys. Every key passed here is already encrypted.</summary>
public interface IKeyGateway
{
    Task<UserKeys> GetUserKeys(long userId);

    /// <summary>Saves the keys only if the user has none.</summary>
    /// <returns>The keys that are stored afterwards.</returns>
    Task<UserKeys> SetUserKeysIfNone(long userId, UserKeys keys);

    /// <returns>Null if the user has no copy.</returns>
    Task<TripKey?> GetTripKey(long tripId, long userId);

    /// <summary>The members of the trip and the people with an open invite to it.</summary>
    Task<IReadOnlyList<TripKeyRecipient>> GetRecipients(long tripId);

    /// <returns>False, saving nothing, if the trip already has a key.</returns>
    Task<bool> CreateTripKeys(long tripId, IReadOnlyList<TripKey> keys);

    Task SaveTripKeys(long requestingUserId, IReadOnlyList<TripKey> keys);

    Task<IReadOnlyList<TripKey>> GetServerWrapped(long userId);

    Task ReplaceServerWrapped(TripKey key);
}
