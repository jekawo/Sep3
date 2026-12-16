using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Layout;

public partial class NavIcon : ComponentBase
{
    [Parameter, EditorRequired] public string Name { get; set; } = "";
}
