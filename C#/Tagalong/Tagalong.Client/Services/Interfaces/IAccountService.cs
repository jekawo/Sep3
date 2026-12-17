using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>The logged-in user's own account.</summary>
public interface IAccountService
{
    /// <summary>The logged-in user's details.</summary>
    Task<UserResponse> GetMeAsync();

    /// <summary>Only the fields that are set are changed. Throws HttpRequestException on a failed response.</summary>
    Task UpdateAsync(UpdateUserRequest request);

    /// <summary>Replaces the recovery code. Forbidden if the password is wrong.</summary>
    Task<string> NewRecoveryCodeAsync(string password);

    /// <summary>Throws HttpRequestException with status 403 when the password is wrong.</summary>
    Task DeleteAsync(string password);
}
