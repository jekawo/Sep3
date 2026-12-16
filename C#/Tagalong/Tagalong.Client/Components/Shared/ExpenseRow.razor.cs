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

public partial class ExpenseRow : ComponentBase
{
    /// <summary>What the expense was for, e.g. "Dinner at Mustafa's".</summary>
    [Parameter, EditorRequired] public string Description { get; set; } = "";

    /// <summary>The TOTAL amount of the expense.</summary>
    [Parameter, EditorRequired] public decimal Amount { get; set; }

    /// <summary>Name of the person who paid – used for the avatar and the "Paid by" text.</summary>
    [Parameter, EditorRequired] public string PaidByName { get; set; } = "";

    /// <summary>Date of the expense (optional).</summary>
    [Parameter] public DateOnly? Date { get; set; }

    /// <summary>Shows a small "edited" tag after the description.</summary>
    [Parameter] public bool Edited { get; set; }

    /// <summary>false = hide "Paid by …" (e.g. personal payments, where it's always you). The date is still shown.</summary>
    [Parameter] public bool ShowPaidBy { get; set; } = true;

    /// <summary>true = the logged-in user paid: the avatar says "You".</summary>
    [Parameter] public bool IsYou { get; set; }

    /// <summary>Shown instead of "Paid by …", e.g. "Only for you" for a personal payment.</summary>
    [Parameter] public string? Note { get; set; }

    /// <summary>Show the pencil button at the far right.</summary>
    [Parameter] public bool ShowEdit { get; set; }

    /// <summary>Called when the pencil is clicked.</summary>
    [Parameter] public EventCallback OnEdit { get; set; }


    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // "620 kr", "12.5 kr"
    private string AmountText => $"{Amount.ToString("0.##", Culture)} kr";

    // "Paid by Emre · 5 Dec", "Paid by Emre", "5 Dec", or null
    private string? SubLine
    {
        get
        {
            var paidBy = Note ?? (ShowPaidBy ? $"Paid by {PaidByName}" : null);
            var date = Date?.ToString("d MMM", Culture);
            var parts = new[] { paidBy, date }.Where(p => !string.IsNullOrWhiteSpace(p));
            var result = string.Join(" · ", parts);
            return result.Length == 0 ? null : result;
        }
    }
}
