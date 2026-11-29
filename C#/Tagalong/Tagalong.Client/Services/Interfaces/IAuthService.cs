using Tagalong.Client.Models;

namespace Tagalong.Client.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(string username, string password);
    
    Task RegisterAsync(
        string username, string email, string password);
}
