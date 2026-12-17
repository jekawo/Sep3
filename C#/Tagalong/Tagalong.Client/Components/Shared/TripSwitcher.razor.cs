using Microsoft.AspNetCore.Components;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

/// <summary>Changes which trip the page shows.</summary>
public partial class TripSwitcher : ComponentBase
{
    /// <summary>All the user's trips, in the order to show them (soonest first).</summary>
    [Parameter, EditorRequired] public List<TripDto> Trips { get; set; } = new();

    /// <summary>The trip the page is currently showing.</summary>
    [Parameter] public int? SelectedTripId { get; set; }

    /// <summary>Called when the user picks a trip. The page navigates to that trip.</summary>
    [Parameter] public EventCallback<TripDto> OnTripSelected { get; set; }

    private bool isOpen;

    private TripDto? SelectedTrip => Trips.FirstOrDefault(t => t.Id == SelectedTripId);

    private async Task Choose(TripDto trip)
    {
        isOpen = false;
        if (trip.Id != SelectedTripId)
            await OnTripSelected.InvokeAsync(trip);
    }
}
