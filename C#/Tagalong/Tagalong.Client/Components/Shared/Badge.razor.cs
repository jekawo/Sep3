using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>A small coloured label.</summary>
public partial class Badge : ComponentBase
{
    public enum BadgeType { Info, Success, Warning, Danger, Accent }

    /// <summary>Figma: Type. Info = cherry tint, Success = lime, Warning = amber, Danger = pink, Accent = cyan (e.g. the transport on a TravelCard).</summary>
    [Parameter] public BadgeType Type { get; set; } = BadgeType.Info;

    /// <summary>The text inside the badge.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
