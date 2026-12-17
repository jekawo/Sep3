using Grpc.Core;
using WebApi.Gateways.Interfaces;
using WebApi.Models.User;
// The generated gRPC types share names with our own models, so they are used through an alias.
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>User accounts, stored by the data server.</summary>
public class GrpcUserGateway(Proto.UserService.UserServiceClient client) : IUserGateway
{
    /// <inheritdoc />
    public Task<User?> GetById(long id) => OrNull(async () =>
        await client.GetCredentialsByIdAsync(new Proto.GetUserByIdRequest { Id = id }));

    /// <inheritdoc />
    public Task<User?> GetByLogin(string usernameOrEmail) => OrNull(async () =>
        await client.GetCredentialsByLoginAsync(
            new Proto.GetCredentialsByLoginRequest { UsernameOrEmail = usernameOrEmail }));

    /// <inheritdoc />
    public async Task Create(UserCreation user) =>
        await client.CreateUserAsync(new Proto.CreateUserRequest
        {
            Username = user.Username,
            Email = user.Email,
            Name = user.Name,
            PasswordHash = user.PasswordHash,
            PasswordSalt = user.Salt,
            PublicKey = user.Keys.PublicKey,
            WrappedPrivateKey = user.Keys.WrappedPrivateKey,
            KeySalt = user.Keys.KeySalt,
            RecoveryWrappedPrivateKey = user.Keys.RecoveryWrappedPrivateKey
        });

    /// <inheritdoc />
    public async Task<bool> Update(UserUpdate update)
    {
        var request = new Proto.UpdateUserRequest { UserId = update.Id };

        // Setting an optional proto field is what marks it as sent, so only the changed ones are set.
        if (update.Username is not null)
        {
            request.Username = update.Username;
        }

        if (update.Email is not null)
        {
            request.Email = update.Email;
        }

        if (update.Name is not null)
        {
            request.Name = update.Name;
        }

        if (update.PasswordHash is not null)
        {
            request.PasswordHash = update.PasswordHash;
            request.PasswordSalt = update.Salt ?? throw new ArgumentException("A password hash needs a salt.", nameof(update));
        }

        if (update.WrappedPrivateKey is not null)
        {
            request.WrappedPrivateKey = update.WrappedPrivateKey;
            request.KeySalt = update.KeySalt ?? throw new ArgumentException("A wrapped key needs a salt.", nameof(update));
        }

        if (update.RecoveryWrappedPrivateKey is not null)
        {
            request.RecoveryWrappedPrivateKey = update.RecoveryWrappedPrivateKey;
        }

        var result = await client.UpdateUserAsync(request);

        return result.Updated;
    }

    /// <inheritdoc />
    public async Task<UserDeletion?> Delete(long id)
    {
        try
        {
            var result = await client.DeleteUserAsync(new Proto.DeleteUserRequest { UserId = id });

            return new UserDeletion(result.TripIds.ToList(), result.StoredFileNames.ToList());
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }

    // "Not found" is a normal answer here, not an error: a login with an unknown name must give 401.
    private static async Task<User?> OrNull(Func<Task<Proto.UserCredentials>> call)
    {
        try
        {
            var credentials = await call();

            return new User
            {
                Id = credentials.User.Id,
                Username = credentials.User.Username,
                Email = credentials.User.Email,
                // An unset optional proto string reads as "", so check HasName to keep null.
                Name = credentials.User.HasName ? credentials.User.Name : null,
                PasswordHash = credentials.PasswordHash,
                Salt = credentials.PasswordSalt
            };
        }
        // "when" only catches the exception if the condition is true.
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }
}
