using Tagalong.Contracts.Request;
using WebApi.Models.User;

namespace WebApi.Services.Interfaces;

/// <summary>User accounts.</summary>
public interface IUserService
{
    /// <summary>Registers a user and returns the recovery code.</summary>
    /// <returns>The recovery code, which is shown once.</returns>
    Task<ServiceResult<string>> Create(CreateUserRequest request);
    /// <summary>Resets the password with the recovery code and returns a new code, or null if it was wrong.</summary>
    /// <returns>A new recovery code, or null if the old one or the user is wrong.</returns>
    Task<string?> Recover(RecoverAccountRequest request);
    /// <summary>Replaces the recovery code.</summary>
    Task<ServiceResult<string>> NewRecoveryCode(long id, string password);
    /// <summary>Changes the account. Requires the current password.</summary>
    Task<ServiceResult> Update(long id, UpdateUserRequest request);
    /// <summary>Deletes the account and returns the trips it was part of.</summary>
    /// <returns>On success, the trips the user is still a member of.</returns>
    Task<ServiceResult<List<long>>> Delete(long id, string password);
    /// <summary>Returns a user by id.</summary>
    Task<User?> Get(long id);
    /// <summary>Returns the user if the password matches, otherwise null.</summary>
    Task<User?> LoginByUsernameOrEmail(string usernameOrEmail, string password);
}
