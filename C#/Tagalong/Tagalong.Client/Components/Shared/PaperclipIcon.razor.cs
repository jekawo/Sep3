using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>The attachment icon.</summary>
public partial class PaperclipIcon : ComponentBase
{
    [Parameter] public int Size { get; set; } = 14;
}
