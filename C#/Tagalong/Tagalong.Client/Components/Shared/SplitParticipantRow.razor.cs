using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>Picks whether a participant shares an expense and shows their part.</summary>
public partial class SplitParticipantRow : ComponentBase
{
    /// <summary>The person's name.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>true for the logged-in user – shows the "You" avatar and "(you)" after the name.</summary>
    [Parameter] public bool IsYou { get; set; }

    /// <summary>Is this person part of the split?</summary>
    [Parameter] public bool Checked { get; set; }

    /// <summary>Called with the new value when the row is clicked.</summary>
    [Parameter] public EventCallback<bool> CheckedChanged { get; set; }

    /// <summary>This person's share of the amount. Only shown when the row is checked.</summary>
    [Parameter] public decimal? Share { get; set; }

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private Task Toggle(ChangeEventArgs e) =>
        CheckedChanged.InvokeAsync(e.Value is bool b ? b : !Checked);
}
