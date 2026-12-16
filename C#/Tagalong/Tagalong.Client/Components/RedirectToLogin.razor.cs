using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components;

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
