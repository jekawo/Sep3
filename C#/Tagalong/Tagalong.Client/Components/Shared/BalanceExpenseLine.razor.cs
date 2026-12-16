using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class BalanceExpenseLine : ComponentBase
{
    /// <summary>What the expense was for, e.g. "Dinner at Mustafa's".</summary>
    [Parameter, EditorRequired] public string Description { get; set; } = "";

    /// <summary>true = you paid (they owe you their share), false = the other person paid (you owe your share).</summary>
    [Parameter] public bool PaidByYou { get; set; }

    /// <summary>The other person in this balance row.</summary>
    [Parameter, EditorRequired] public string OtherName { get; set; } = "";

    /// <summary>The part of the expense that moves between you two (always positive).</summary>
    [Parameter] public decimal Share { get; set; }

    /// <summary>Shows a small "edited" tag after the description.</summary>
    [Parameter] public bool Edited { get; set; }

    /// <summary>Show the pencil button at the far right.</summary>
    [Parameter] public bool ShowEdit { get; set; }

    /// <summary>Called when the pencil is clicked.</summary>
    [Parameter] public EventCallback OnEdit { get; set; }

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // "207 kr", "312.5 kr"
    private string ShareText => $"{Share.ToString("0.##", Culture)} kr";

    private string SubLine => PaidByYou
        ? $"Paid by you · {OtherName}'s share {ShareText}"
        : $"Paid by {OtherName} · your share {ShareText}";
}
