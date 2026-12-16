using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class Modal : ComponentBase
{
    /// <summary>true = the modal is open.</summary>
    [Parameter] public bool Show { get; set; }

    /// <summary>Called when the user clicks the dim area or presses Escape. The page sets Show = false.</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>What goes inside the card.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Max width of the card as a CSS value, e.g. "360px". Default is 480px.</summary>
    [Parameter] public string? Width { get; set; }

    private ElementReference backdrop;
    private bool wasShown;

    // Only close when the click both started and ended on the dim area.
    // (Selecting text in the card and letting go outside it should not close the modal.)
    private bool pressedOnBackdrop;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // When the modal opens, move focus into it so Escape works straight away
        if (Show && !wasShown)
            await backdrop.FocusAsync();

        wasShown = Show;
    }

    private async Task BackdropClick()
    {
        if (!pressedOnBackdrop)
            return;

        pressedOnBackdrop = false;
        await OnClose.InvokeAsync();
    }

    private async Task KeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
            await OnClose.InvokeAsync();
    }
}
