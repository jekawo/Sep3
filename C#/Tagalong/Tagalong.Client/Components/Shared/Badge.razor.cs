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

public partial class Badge : ComponentBase
{
    public enum BadgeType { Info, Success, Warning, Danger, Accent }

    /// <summary>Figma: Type. Info = cherry tint, Success = lime, Warning = amber, Danger = pink, Accent = cyan (e.g. the transport on a TravelCard).</summary>
    [Parameter] public BadgeType Type { get; set; } = BadgeType.Info;

    /// <summary>The text inside the badge.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
