using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>A circle with a person's initials.</summary>
public partial class Avatar : ComponentBase
{
    [Parameter, EditorRequired] public string Name { get; set; } = "";
    [Parameter] public bool IsYou { get; set; }
    [Parameter] public bool Small { get; set; }

    /// <summary>The big cherry avatar on the Account page.</summary>
    [Parameter] public bool Large { get; set; }

    // "Rumeysa Erdogan" → "RE", "Emre" → "E"
    // title attribute shows the full name when you hover over an avatar
    private string Initials =>
        string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(p => char.ToUpperInvariant(p[0])));
}
