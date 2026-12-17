using Tagalong.Contracts.Response;
using WebApi.Models.User;

namespace WebApi.Services.Interfaces;

/// <summary>Login sessions.</summary>
public interface IAuthenticationService
{
    /// <summary>Creates the access and refresh tokens for a user who has proven who they are.</summary>
    /// <summary>Issues a new access token and refresh token for a user whose identity is already confirmed.</summary>
    /// <summary>Exchanges a refresh token for new tokens. Null if it is unknown, expired or already used.</summary>
    /// <param name="privateKey">The user's opened private key, carried by both tokens.</param>
    Task<LoginResponse> CreateLogin(User user, byte[] privateKey);

    /// <summary>Exchanges a refresh token for a new login. Returns null if the token cannot be used.</summary>
    Task<LoginResponse?> Refresh(string refreshToken);

    /// <summary>Ends all sessions of the user the token belongs to, on every device.</summary>
    /// <returns>The user, or null for an unknown token.</returns>
    Task<long?> Logout(string refreshToken);
}
