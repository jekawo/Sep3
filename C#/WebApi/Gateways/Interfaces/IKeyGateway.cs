using WebApi.Models.Trips;
using WebApi.Models.User;

namespace WebApi.Gateways.Interfaces;

/// <summary>Stores keys. Every key passed here is already encrypted.</summary>
public interface IKeyGateway
{
    /// <summary>Returns a user's key pair in its stored, encrypted form.</summary>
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

    /// <summary>Saves copies of a trip key made by a user who already holds one.</summary>
    Task SaveTripKeys(long requestingUserId, IReadOnlyList<TripKey> keys);

    /// <summary>The user's trip key copies that are still encrypted with the server key.</summary>
    Task<IReadOnlyList<TripKey>> GetServerWrapped(long userId);

    /// <summary>Replaces a server-encrypted copy with one encrypted for the user.</summary>
    Task ReplaceServerWrapped(TripKey key);
}
