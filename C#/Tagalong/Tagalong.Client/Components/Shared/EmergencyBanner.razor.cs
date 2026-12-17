using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>The emergency number, ready to call.</summary>
public partial class EmergencyBanner : ComponentBase
{
    /// <summary>The local emergency number, e.g. "112".</summary>
    [Parameter, EditorRequired] public string Number { get; set; } = "";

    /// <summary>Small text under the number, e.g. "Police, fire and ambulance in Germany".</summary>
    [Parameter, EditorRequired] public string Details { get; set; } = "";

    // Spaces removed so every phone can dial it
    private string TelHref => "tel:" + string.Concat(Number.Where(c => !char.IsWhiteSpace(c)));
}
