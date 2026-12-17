using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components;

/// <summary>Sends visitors who are not logged in to the login page and back afterwards.</summary>
public partial class RedirectToLogin : ComponentBase
{
    public RedirectToLogin(NavigationManager nav)
    {
        Nav = nav;
    }

    private readonly NavigationManager Nav;

    protected override void OnInitialized()
    {
        var returnUrl = "/" + Nav.ToBaseRelativePath(Nav.Uri);

        Nav.NavigateTo($"/login?returnUrl={Uri.EscapeDataString(returnUrl)}", replace: true);
    }
}
