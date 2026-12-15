using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

public class HttpAccountService(HttpClient client, TokenStore tokenStore) : IAccountService
{
    public async Task<UserResponse> GetMeAsync()
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Get, "/api/users/me");

        UserResponse? user = await response.Content.ReadFromJsonAsync<UserResponse>();
        return user ?? throw new Exception("Could not load the account");
    }

    public async Task UpdateAsync(UpdateUserRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Put, "/api/users", request);
    }

    public async Task DeleteAsync(string password)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Delete, "/api/users",
                new DeleteUserRequest { Password = password });
    }
}
