using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using Tagalong.Client.Services;

namespace Tagalong.Client.Helpers;

public static class AuthorizationHelper
{
    /// <summary>Sends a request with the logged-in user's token and throws on a failed response.</summary>

    public static async Task<HttpResponseMessage> SendAuthorizedAsync(
        this HttpClient client,
        TokenStore tokenStore,
        HttpMethod method,
        string url,
        object? body = null)
    {
        var token =
            await tokenStore.GetValidAccessTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new HttpRequestException(
                "Authentication required.",
                null,
                HttpStatusCode.Unauthorized);
        }

        using var request =
            new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content =
                JsonContent.Create(body, body.GetType());
        }

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", token);

        if (!string.IsNullOrEmpty(tokenStore.LiveConnectionId))
        {
            request.Headers.Add("X-Connection-Id", tokenStore.LiveConnectionId);
        }

        var response = await client.SendAsync(request);

        // The token is no longer accepted, for example from before files were encrypted: log in again.
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await tokenStore.ClearTokensAsync();
        }

        try
        {
            response.EnsureSuccessStatusCode();

            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    public static void AddBearerToken(
        HttpRequestMessage request,
        TokenStore tokenStore)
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