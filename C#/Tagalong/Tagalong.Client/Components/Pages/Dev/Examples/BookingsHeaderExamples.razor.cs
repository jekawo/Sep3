using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

public partial class BookingsHeaderExamples : ComponentBase
{
    private int tripId = 1;
    private BookingsHeader.BookingsTab tab = BookingsHeader.BookingsTab.Travel;

    private List<TripDto> trips = new()
    {
        new TripDto { Id = 1, Name = "Berlin juleshopping",
                      StartDate = new DateOnly(2026, 12, 4), EndDate = new DateOnly(2026, 12, 7) },
        new TripDto { Id = 2, Name = "Roadtrip Norge",
                      StartDate = new DateOnly(2027, 6, 28), EndDate = new DateOnly(2027, 7, 4) }
    };
}
