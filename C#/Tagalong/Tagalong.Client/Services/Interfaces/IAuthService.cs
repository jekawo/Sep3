using Tagalong.Client.Models;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>Login, registration and sessions.</summary>
public interface IAuthService
{
    Task<LoginResponse> LoginAsync(
        string username, string password);

    /// <returns>The recovery code, to be shown once.</returns>
    Task<string> RegisterAsync(
        string name, string username, string email, string password);

    /// <summary>Sets a new password with the recovery code.</summary>
    /// <returns>The new recovery code.</returns>
    Task<string> RecoverAsync(string usernameOrEmail, string recoveryCode, string newPassword);

    /// <summary>Exchanges the refresh token for new tokens.</summary>
    Task<LoginResponse> RefreshAsync(string refreshToken);

    /// <summary>Ends the session on the server.</summary>
    Task LogoutAsync(string refreshToken);
}