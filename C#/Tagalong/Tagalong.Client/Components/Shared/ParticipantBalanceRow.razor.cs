using Microsoft.AspNetCore.Components;
using System.Globalization;

namespace Tagalong.Client.Components.Shared;

/// <summary>A participant's balance, which can be expanded into its expenses.</summary>
public partial class ParticipantBalanceRow : ComponentBase
{
    /// <summary>The other person's name.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>+ = they owe you, − = you owe them, 0 = settled.</summary>
    [Parameter] public decimal Balance { get; set; }

    /// <summary>The shared expense lines (usually BalanceExpenseLine). No ChildContent = the row can't be expanded.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // Only this component needs to know if it is open, so it is not a parameter
    private bool expanded;

    private bool CanExpand => ChildContent is not null;

    private void Toggle() => expanded = !expanded;

    // Always positive – the text says who owes whom. "318 kr", "312.5 kr"
    private string AmountText => $"{Math.Abs(Balance).ToString("0.##", Culture)} kr";

    private string NetText =>
        Balance > 0 ? $"Net: {Name} owes you {AmountText}"
        : Balance < 0 ? $"Net: you owe {Name} {AmountText}"
        : "Net: settled";
}
