using System.Net.Http.Json;
using System.Net.Http.Headers;
using Tagalong.Client.Services;

namespace Tagalong.Client.Helpers;

public static class AuthorizationHelper
{
    /// <summary>Sends a request with the logged-in user's token and throws on a failed response.</summary>
    public static async Task<HttpResponseMessage> SendAuthorizedAsync(
        this HttpClient client, TokenStore tokenStore, HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        AddBearerToken(request, tokenStore);

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return response;
    }

    public static void AddBearerToken(
        HttpRequestMessage request, TokenStore tokenStore)
    {
        var tokens = tokenStore.Tokens;

        if (tokens is not null &&
            tokens.Expiry > DateTime.UtcNow &&
            !string.IsNullOrWhiteSpace(tokens.Token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", tokens.Token);
        }
    }
}