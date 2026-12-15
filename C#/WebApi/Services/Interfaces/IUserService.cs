using Tagalong.Contracts.Request;
using WebApi.Models.User;

namespace WebApi.Services.Interfaces;

public interface IUserService
{
    Task<ServiceResult> Create(CreateUserRequest request);
    Task<ServiceResult> Update(long id, UpdateUserRequest request);
    /// <returns>On success, the trips the user is still a member of.</returns>
    Task<ServiceResult<List<long>>> Delete(long id, string password);
    Task<User?> Get(long id);
    Task<User?> LoginByUsernameOrEmail(string usernameOrEmail, string password);
}
