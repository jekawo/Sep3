using Tagalong.Contracts.Request;
using WebApi.Models.User;

namespace WebApi.Services.Interfaces;

public interface IUserService
{
    /// <returns>The recovery code, which is shown once.</returns>
    Task<ServiceResult<string>> Create(CreateUserRequest request);
    /// <returns>A new recovery code, or null if the old one or the user is wrong.</returns>
    Task<string?> Recover(RecoverAccountRequest request);
    /// <summary>Replaces the recovery code.</summary>
    Task<ServiceResult<string>> NewRecoveryCode(long id, string password);
    Task<ServiceResult> Update(long id, UpdateUserRequest request);
    Task<ServiceResult> Delete(long id);
    Task<User?> Get(long id);
    Task<User?> LoginByUsernameOrEmail(string usernameOrEmail, string password);
}
