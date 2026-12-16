using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class RecoveryCodeNotice : ComponentBase
{
    public RecoveryCodeNotice(IJSRuntime jS)
    {
        JS = jS;
    }

    private readonly IJSRuntime JS;

    [Parameter, EditorRequired] public string Code { get; set; } = string.Empty;

    [Parameter] public EventCallback OnDone { get; set; }

    private bool copied;

    private async Task CopyAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", Code);
            copied = true;
        }
        catch (JSException)
        {
            // Not allowed by the browser. The code is on screen and can be selected by hand.
        }
    }
}
