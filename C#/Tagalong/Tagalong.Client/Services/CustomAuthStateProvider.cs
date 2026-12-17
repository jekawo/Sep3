using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Tagalong.Client.Services;

/// <summary>Tells Blazor who is logged in.</summary>
public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private ClaimsPrincipal currentUser =
        new ClaimsPrincipal(new ClaimsIdentity());

    public override Task<AuthenticationState>
        GetAuthenticationStateAsync()
    {
        return Task.FromResult(
            new AuthenticationState(currentUser));
    }

    /// <summary>Sets the logged-in user from the token's claims.</summary>
    public void SetAuthenticatedUser(IEnumerable<Claim> claims)
    {
        var identity = new ClaimsIdentity(claims, "jwt");

        currentUser = new ClaimsPrincipal(identity);

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }

    /// <summary>Marks that nobody is logged in.</summary>
    public void SetAnonymousUser()
    {
        currentUser =
            new ClaimsPrincipal(new ClaimsIdentity());

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }
}