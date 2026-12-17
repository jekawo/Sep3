using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>A group of settings rows.</summary>
public partial class SettingsList : ComponentBase
{
    /// <summary>The rows – usually SettingsRow components.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
