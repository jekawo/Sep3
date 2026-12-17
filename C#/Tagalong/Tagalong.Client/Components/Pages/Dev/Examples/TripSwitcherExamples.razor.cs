using Microsoft.AspNetCore.Components;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

/// <summary>Component gallery examples for TripSwitcher.</summary>
public partial class TripSwitcherExamples : ComponentBase
{
    private int? selectedId = 1;

    // Soonest first, like the real page will sort them
    private readonly List<TripDto> trips = new()
    {
        new TripDto { Id = 1, Name = "Berlin juleshopping", Destination = "Berlin, Tyskland",
                      StartDate = new DateOnly(2026, 12, 5), EndDate = new DateOnly(2026, 12, 7) },
        new TripDto { Id = 2, Name = "Roadtrip Norge", Destination = "Bergen, Norge",
                      StartDate = new DateOnly(2027, 6, 28), EndDate = new DateOnly(2027, 7, 4) },
        new TripDto { Id = 4, Name = "Weekend somewhere" }   // no dates → no date line
    };
}
