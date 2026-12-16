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
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class PersonalBudget : ComponentBase
{
    /// <summary>The user's personal budget for the trip.</summary>
    [Parameter] public decimal Budget { get; set; }

    /// <summary>The user's share of the expenses so far.</summary>
    [Parameter] public decimal Spent { get; set; }

    /// <summary>Prices of the activities the user voted for.</summary>
    [Parameter] public decimal Planned { get; set; }

    private decimal Left => Budget - Spent - Planned;
    private bool IsOver => Left < 0;

    // Spent = Spent / Budget, clamped to 0–100 %.
    private decimal SpentPercent => Clamp(PercentOfBudget(Spent), 0, 100);

    // Planned gets whatever room is left, so the two parts never go past 100 %.
    private decimal PlannedPercent => Clamp(PercentOfBudget(Planned), 0, 100 - SpentPercent);

    // No budget (0) but money used → that part fills the bar instead of dividing by zero
    private decimal PercentOfBudget(decimal value) =>
        Budget > 0 ? value / Budget * 100 : (value > 0 ? 100 : 0);

    private static decimal Clamp(decimal value, decimal min, decimal max) => Math.Min(Math.Max(value, min), max);

    private string BarLabel =>
        $"Spent {N(Spent)} kr and planned {N(Planned)} kr of {N(Budget)} kr" + (IsOver ? ", over budget" : "");

    // "1.720", "-160"
    private static string N(decimal amount) => Kroner.Whole(amount);

    // CSS widths need a dot as decimal separator
    private static string Css(decimal percent) => percent.ToString("0.##", CultureInfo.InvariantCulture);
}
