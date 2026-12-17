using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using Tagalong.Client.Services;

namespace Tagalong.Client.Helpers;

/// <summary>Sends requests to the WebApi with the logged-in user's token.</summary>
public static class AuthorizationHelper
{
    /// <summary>Sends a request with the logged-in user's token and throws on a failed response.</summary>

    /// <summary>
    /// Sends the request with a valid access token and throws an ApiException if the API reports an error.
    /// </summary>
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

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            throw new ApiException(await ReadDetailAsync(response), response.StatusCode);
        }
    }

    // The WebApi explains many errors in the "detail" field of a problem response.
    private static async Task<string?> ReadDetailAsync(HttpResponseMessage response)
    {
        try
        {
            return (await response.Content.ReadFromJsonAsync<Problem>())?.Detail;
        }
        catch (Exception)
        {
            // Not every error has a JSON body; the status code still says what happened.
            return null;
        }
    }

    /// <summary>The part of a problem response that is shown to the user.</summary>
    private sealed record Problem(string? Detail);

    /// <summary>Sets the Authorization header of the request.</summary>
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