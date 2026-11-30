using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Tagalong.Client.Services;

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

    public void SetAuthenticatedUser(IEnumerable<Claim> claims)
    {
        var identity = new ClaimsIdentity(claims, "jwt");

        currentUser = new ClaimsPrincipal(identity);

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }

    public void SetAnonymousUser()
    {
        currentUser =
            new ClaimsPrincipal(new ClaimsIdentity());

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync());
    }
}