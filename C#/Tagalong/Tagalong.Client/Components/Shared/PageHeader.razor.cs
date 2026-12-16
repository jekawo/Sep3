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
using Tagalong.Client.Helpers;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class PageHeader : ComponentBase
{
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>Where the back link goes when the page was not opened with "?from=". Leave out for no back link.</summary>
    [Parameter] public string? BackHref { get; set; }

    /// <summary>The page BackHref goes to, shown as "Back to …" on desktop.</summary>
    [Parameter] public string BackLabel { get; set; } = "My trips";

    [SupplyParameterFromQuery(Name = "from")]
    public string? From { get; set; }

    private (string Href, string Label) back;

    protected override void OnParametersSet() =>
        back = BackLinks.Resolve(From, BackHref ?? "trips", BackLabel);
}
