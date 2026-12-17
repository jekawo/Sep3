using Microsoft.AspNetCore.Components;
using Tagalong.Client.Helpers;

namespace Tagalong.Client.Components.Shared;

/// <summary>A page's title and back link.</summary>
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
