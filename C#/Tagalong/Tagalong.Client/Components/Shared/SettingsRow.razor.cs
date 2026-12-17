using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>One row in a settings list.</summary>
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
