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

public partial class SettingsRow : ComponentBase
{
    /// <summary>e.g. "Change password".</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>Small grey text under the title (optional).</summary>
    [Parameter] public string? Subtitle { get; set; }

    /// <summary>A NavIcon name, e.g. "lock" or "phone".</summary>
    [Parameter, EditorRequired] public string Icon { get; set; } = "";

    /// <summary>true = the title uses the danger colour, e.g. "Delete account".</summary>
    [Parameter] public bool Danger { get; set; }

    /// <summary>Called when the row is clicked. The page decides what to open.</summary>
    [Parameter] public EventCallback OnClick { get; set; }
}
