using System.Net.Http.Headers;
using Tagalong.Client.Services;

namespace Tagalong.Client.Helpers;

public static class AuthorizationHelper
{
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