using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

/// <summary>The logged-in user's account, through the WebApi.</summary>
public class HttpAccountService(HttpClient client, TokenStore tokenStore) : IAccountService
{
    /// <inheritdoc />
    public async Task<UserResponse> GetMeAsync()
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Get, "/api/users/me");

        UserResponse? user = await response.Content.ReadFromJsonAsync<UserResponse>();
        return user ?? throw new Exception("Could not load the account");
    }

    /// <inheritdoc />
    public async Task UpdateAsync(UpdateUserRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Put, "/api/users", request);
    }

    /// <inheritdoc />
    public async Task<string> NewRecoveryCodeAsync(string password)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, "/api/users/recovery-code", new NewRecoveryCodeRequest { Password = password });

        return (await response.Content.ReadFromJsonAsync<RecoveryCodeResponse>())?.RecoveryCode
               ?? throw new Exception("The response had no recovery code");
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string password)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Delete, "/api/users",
                new DeleteUserRequest { Password = password });
    }
}
