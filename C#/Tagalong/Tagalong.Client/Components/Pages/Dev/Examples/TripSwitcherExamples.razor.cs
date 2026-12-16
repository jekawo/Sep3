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

public partial class TripSwitcherExamples : ComponentBase
{
    private int? selectedId = 1;

    // Soonest first, like the real page will sort them
    private List<TripDto> trips = new()
    {
        new TripDto { Id = 1, Name = "Berlin juleshopping", Destination = "Berlin, Tyskland",
                      StartDate = new DateOnly(2026, 12, 5), EndDate = new DateOnly(2026, 12, 7) },
        new TripDto { Id = 2, Name = "Roadtrip Norge", Destination = "Bergen, Norge",
                      StartDate = new DateOnly(2027, 6, 28), EndDate = new DateOnly(2027, 7, 4) },
        new TripDto { Id = 4, Name = "Weekend somewhere" }   // no dates → no date line
    };
}
