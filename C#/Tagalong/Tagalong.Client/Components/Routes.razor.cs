using Microsoft.AspNetCore.Components;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services;

namespace Tagalong.Client.Components;

/// <summary>The router. Loads the saved session before pages are shown.</summary>
public partial class Routes : ComponentBase
{
    public Routes(TokenStore session)
    {
        Session = session;
    }

    private readonly TokenStore Session;

    private bool initialized;
    private string? error;

    protected override async Task OnAfterRenderAsync(
        bool firstRender)
    {
        if (firstRender)
        {
            await InitializeSessionAsync();
        }
    }

    private async Task InitializeSessionAsync()
    {
        error = null;

        try
        {
            await Session.InitializeAsync();

            initialized = true;
        }
        catch (Exception)
        {
            error = "Unable to initialize session. Please try again.";
        }

        StateHasChanged();
    }

    private static bool IsPublic(RouteData routeData) =>
        routeData.PageType.IsDefined(typeof(PublicPageAttribute), inherit: true);
}
