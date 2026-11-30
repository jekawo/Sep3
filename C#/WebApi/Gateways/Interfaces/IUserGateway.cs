using WebApi.Models.User;

namespace WebApi.Gateways.Interfaces;

public interface IUserGateway
{
    Task<User?> GetById(long id);

    /// <summary>Finds a user by username or email, ignoring case.</summary>
    Task<User?> GetByLogin(string usernameOrEmail);

    Task Create(UserCreation user);
    Task Update(User user);
    Task Delete(long id);
}
