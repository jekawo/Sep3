using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

public partial class ExpenseRowExamples : ComponentBase
{
    private string? lastEdit;

    private record Sample(string Caption, string Description, decimal Amount, string PaidBy,
        DateOnly? Date, bool Edited = false, bool ShowPaidBy = true, bool ShowEdit = false);

    private readonly List<Sample> expenses = new()
    {
        new("Default: paid by + date", "Dinner at Mustafa's", 620m, "Emre Kekec", new DateOnly(2026, 12, 5)),
        new("Edited + edit button", "Museum tickets", 76m, "Rumeysa Erdogan", new DateOnly(2026, 12, 6), Edited: true, ShowEdit: true),
        new("No date", "Groceries for the flat", 312.5m, "Katalina Haritova", null, ShowEdit: true),
        new("ShowPaidBy = false (personal payment)", "Souvenir magnet", 35m, "Rumeysa Erdogan", new DateOnly(2026, 12, 7), ShowPaidBy: false),
        new("Long description + big amount", "Airport taxi for all five of us, including the extra luggage fee", 1849.99m, "Jesper Wohlgemuth", new DateOnly(2026, 12, 4), Edited: true, ShowEdit: true)
    };
}
