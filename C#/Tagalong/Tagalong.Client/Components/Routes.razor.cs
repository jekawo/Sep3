using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components;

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
