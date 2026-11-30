using System.Net.Http.Json;
using Tagalong.Client.Models;
using Tagalong.Client.Services.Interfaces;

namespace Tagalong.Client.Services;

public class HttpAuthService : IAuthService
{
    private readonly HttpClient client;

    public HttpAuthService(HttpClient client)
    {
        this.client = client;
    }

    public async Task<LoginResponse> LoginAsync(
        string username, string password)
    {
        var request = new
        {
            UsernameOrEmail = username,
            Password = password
        };

        using HttpResponseMessage response =
            await client.PostAsJsonAsync("/api/users/login", request);

        response.EnsureSuccessStatusCode();

        LoginResponse? login =
            await response.Content.ReadFromJsonAsync<LoginResponse>();

        return login ?? throw new Exception("Could not log in");
    }
    public async Task RegisterAsync(
        string username, string email, string password)
    {
        var request = new
        {
            Username = username,
            Email = email,
            Password = password
        };

        using HttpResponseMessage response =
            await client.PostAsJsonAsync("/api/users", request);

        response.EnsureSuccessStatusCode();
    }
}

