using System.Security.Claims;
using Tagalong.Client.Helpers;

namespace Tagalong.Client.Services;

/// <summary>The logged-in user, read from the access token.</summary>
public class CurrentUser(TokenStore tokenStore)
{
    /// <summary>0 when nobody is logged in.</summary>
    public int Id => int.TryParse(Claim(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public string Name => Claim(ClaimTypes.Name) ?? string.Empty;

    private string? Claim(string type) => tokenStore.Tokens is { } tokens
        ? JwtHelper.GetClaims(tokens.Token).FirstOrDefault(claim => claim.Type == type)?.Value
        : null;
}
