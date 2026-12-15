using Tagalong.Contracts.Request;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.User;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

public class UserService(
    IUserGateway users,
    IRefreshTokenGateway refreshTokens,
    RevokedSessions revokedSessions) : IUserService
{
    private const string UsernameTaken = "The username is already taken.";
    private const string EmailTaken = "The email is already in use.";
    private const string UnknownUser = "The user does not exist.";
    private const string NothingToUpdate = "Send at least one of name, username, email or password.";

    public async Task<ServiceResult> Create(CreateUserRequest request)
    {
        // Two simultaneous registrations could both pass these checks,
        // so the database also requires usernames and emails to be unique.
        // A username cannot contain "@", so each lookup can only match its own kind.
        if (await users.GetByLogin(request.Username) is not null)
        {
            return ServiceResult.Conflict(UsernameTaken);
        }

        if (await users.GetByLogin(request.Email) is not null)
        {
            return ServiceResult.Conflict(EmailTaken);
        }

        var (salt, hash) = HashPassword(request.Password);

        await users.Create(new UserCreation(request.Username, request.Email, request.Name.Trim(), hash, salt));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> Update(long id, UpdateUserRequest request)
    {
        // Empty fields mean "unchanged", like everywhere else in this method.
        string? username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim();
        string? email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        string? name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
        string? password = string.IsNullOrWhiteSpace(request.Password) ? null : request.Password;

        if (username is null && email is null && name is null && password is null)
        {
            return ServiceResult.Invalid(NothingToUpdate);
        }

        var user = await users.GetById(id);

        if (user is null)
        {
            return ServiceResult.NotFound(UnknownUser);
        }

        // A valid token is not enough to change the account, so a stolen token
        // cannot be used to change the password.
        if (!VerifyPassword(request.PreviousPassword, user))
        {
            return ServiceResult.Forbidden();
        }

        if (username is not null)
        {
            var owner = await users.GetByLogin(username);

            if (owner is not null && owner.Id != id)
            {
                return ServiceResult.Conflict(UsernameTaken);
            }
        }

        if (email is not null)
        {
            var owner = await users.GetByLogin(email);

            if (owner is not null && owner.Id != id)
            {
                return ServiceResult.Conflict(EmailTaken);
            }
        }

        string? salt = null;
        string? hash = null;

        if (password is not null)
        {
            // Assigns both values from the returned tuple at once. A new password also gets a new salt.
            (salt, hash) = HashPassword(password);
        }

        // Only the fields that were sent reach the data server; the rest keep their values.
        if (!await users.Update(new UserUpdate(id, username, email, name, hash, salt)))
        {
            // Cannot happen, since at least one field is set, but a silent no-op would hide a bug.
            throw new InvalidOperationException("The data server did not update the user.");
        }

        // After a password change every device has to log in again once its access token expires.
        if (password is not null)
        {
            await refreshTokens.DeleteAllForUser(id);
        }

        return ServiceResult.Success();
    }

    public Task<User?> Get(long id) => users.GetById(id);

    public async Task<ServiceResult<List<long>>> Delete(long id, string password)
    {
        var user = await users.GetById(id);

        if (user is null)
        {
            return ServiceResult<List<long>>.Failure(ServiceResult.NotFound(UnknownUser));
        }

        // Like Update: a stolen access token alone must not be enough to delete the account.
        if (!VerifyPassword(password, user))
        {
            return ServiceResult<List<long>>.Failure(ServiceResult.Forbidden());
        }

        // The data server also removes the refresh tokens, in the same transaction.
        var tripIds = await users.Delete(id);

        if (tripIds is null)
        {
            return ServiceResult<List<long>>.Failure(ServiceResult.NotFound(UnknownUser));
        }

        revokedSessions.Revoke(id);

        return tripIds;
    }

    public async Task<User?> LoginByUsernameOrEmail(string usernameOrEmail, string password)
    {
        var user = await users.GetByLogin(usernameOrEmail);

        return user is not null && VerifyPassword(password, user)
            ? user
            : null;
    }

    // The salt and hash travel as Base64 strings and are only bytes while hashing.
    private static (string Salt, string Hash) HashPassword(string password)
    {
        var (salt, hash) = PasswordHasher.Hash(password);

        return (Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    private static bool VerifyPassword(string password, User user) => PasswordHasher.Verify(
        password,
        Convert.FromBase64String(user.Salt),
        Convert.FromBase64String(user.PasswordHash));
}
