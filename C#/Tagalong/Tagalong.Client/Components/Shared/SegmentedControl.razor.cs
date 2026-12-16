using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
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

public partial class SegmentedControl : ComponentBase
{
    /// <summary>Text of the left option (index 0).</summary>
    [Parameter, EditorRequired] public string First { get; set; } = "";

    /// <summary>Text of the right option (index 1).</summary>
    [Parameter, EditorRequired] public string Second { get; set; } = "";

    /// <summary>0 = First is selected, 1 = Second is selected.</summary>
    [Parameter] public int SelectedIndex { get; set; }

    /// <summary>Called with the new index when the user picks the other option.</summary>
    [Parameter] public EventCallback<int> SelectedIndexChanged { get; set; }

    private async Task Select(int index)
    {
        // Clicking the option that is already selected does nothing
        if (index == SelectedIndex)
            return;

        await SelectedIndexChanged.InvokeAsync(index);
    }
}
