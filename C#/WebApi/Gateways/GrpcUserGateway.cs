using Grpc.Core;
using WebApi.Gateways.Interfaces;
using WebApi.Models.User;
// The generated gRPC types share names with our own models, so they are used through an alias.
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcUserGateway(Proto.UserService.UserServiceClient client) : IUserGateway
{
    public Task<User?> GetById(long id) => OrNull(async () =>
        await client.GetCredentialsByIdAsync(new Proto.GetUserByIdRequest { Id = id }));

    public Task<User?> GetByLogin(string usernameOrEmail) => OrNull(async () =>
        await client.GetCredentialsByLoginAsync(
            new Proto.GetCredentialsByLoginRequest { UsernameOrEmail = usernameOrEmail }));

    public async Task Create(UserCreation user) =>
        await client.CreateUserAsync(new Proto.CreateUserRequest
        {
            Username = user.Username,
            Email = user.Email,
            PasswordHash = user.PasswordHash,
            PasswordSalt = user.Salt
        });

    // The data server has no calls for these yet. The exception is reported as 501 Not Implemented.
    public Task Update(User user) =>
        throw new NotImplementedException("Updating users is not implemented yet.");

    public Task Delete(long id) =>
        throw new NotImplementedException("Deleting users is not implemented yet.");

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
