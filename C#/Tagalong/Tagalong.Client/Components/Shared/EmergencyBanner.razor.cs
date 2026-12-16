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

public partial class EmergencyBanner : ComponentBase
{
    /// <summary>The local emergency number, e.g. "112".</summary>
    [Parameter, EditorRequired] public string Number { get; set; } = "";

    /// <summary>Small text under the number, e.g. "Police, fire and ambulance in Germany".</summary>
    [Parameter, EditorRequired] public string Details { get; set; } = "";

    // Spaces removed so every phone can dial it
    private string TelHref => "tel:" + string.Concat(Number.Where(c => !char.IsWhiteSpace(c)));
}
