using WebApi.Models.User;

namespace WebApi.Gateways.Interfaces;

public interface IUserGateway
{
    Task<User?> GetById(long id);

    /// <summary>Finds a user by username or email, ignoring case.</summary>
    Task<User?> GetByLogin(string usernameOrEmail);

    Task Create(UserCreation user);
    /// <summary>Changes only the fields that are set.</summary>
    /// <returns>False if nothing was changed.</returns>
    Task<bool> Update(UserUpdate update);

    /// <summary>Removes the user's personal data and anonymizes the account.</summary>
    /// <returns>See <see cref="UserDeletion"/>, or null if there is no such user.</returns>
    Task<UserDeletion?> Delete(long id);
}
