using WebApi.Models.User;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to refresh tokens in the data server.</summary>
public interface IRefreshTokenGateway
{
    /// <summary>Stores a new refresh token.</summary>
    Task Create(StoredRefreshToken token);
    /// <summary>Finds a refresh token by its hash.</summary>
    Task<StoredRefreshToken?> GetByHash(string tokenHash);

    /// <summary>
    /// Marks the token as used and returns true, or returns false if it was already used or does not exist.
    /// Must happen as one atomic operation, so two simultaneous requests cannot both get true.
    /// </summary>
    Task<bool> TryMarkAsUsed(string tokenHash);

    /// <summary>Deletes one refresh token.</summary>
    Task Delete(string tokenHash);
    /// <summary>Deletes all of a user's refresh tokens.</summary>
    Task DeleteAllForUser(long userId);
}
