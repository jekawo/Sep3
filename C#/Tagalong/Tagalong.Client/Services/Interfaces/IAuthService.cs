using Tagalong.Client.Models;

namespace Tagalong.Client.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(string username, string password);
    
    /// <summary>Revokes the refresh token on the server. Does not throw if the server cannot be reached.</summary>
    Task LogoutAsync(string refreshToken);

    Task RegisterAsync(
        string name, string username, string email, string password);
}
