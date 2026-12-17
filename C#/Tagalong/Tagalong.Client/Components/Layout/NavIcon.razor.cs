using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Layout;

/// <summary>The icon of one navigation section.</summary>
public partial class NavIcon : ComponentBase
{
    [Parameter, EditorRequired] public string Name { get; set; } = "";
}
