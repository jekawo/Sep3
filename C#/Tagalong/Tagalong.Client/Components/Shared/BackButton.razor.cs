using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

public partial class BackButton : ComponentBase
{
    [Parameter, EditorRequired] public string Href { get; set; } = "/";

    [Parameter] public string Label { get; set; } = "Back";
}
