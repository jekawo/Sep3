using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>Link back to the previous page.</summary>
public partial class BackButton : ComponentBase
{
    [Parameter, EditorRequired] public string Href { get; set; } = "/";

    [Parameter] public string Label { get; set; } = "Back";
}
