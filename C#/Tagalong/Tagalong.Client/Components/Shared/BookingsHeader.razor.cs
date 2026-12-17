using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

/// <summary>Page header that switches between stays and travel.</summary>
public partial class BookingsHeader : ComponentBase
{
    public BookingsHeader(SelectedTripState state, NavigationManager nav)
    {
        State = state;
        Nav = nav;
    }

    private readonly SelectedTripState State;
    private readonly NavigationManager Nav;

    public enum BookingsTab { Stays, Travel }

    [Parameter, EditorRequired] public List<TripDto> Trips { get; set; } = new();

    [Parameter, EditorRequired] public int TripId { get; set; }

    /// <summary>The tab of the page that uses this header.</summary>
    [Parameter, EditorRequired] public BookingsTab Tab { get; set; }

    /// <summary>Optional. When set, it is called instead of navigating to the other tab (used by the gallery).</summary>
    [Parameter] public EventCallback<BookingsTab> OnTabSelected { get; set; }

    /// <summary>Optional. When set, it is called instead of navigating to the other trip (used by the gallery).</summary>
    [Parameter] public EventCallback<TripDto> OnTripSelected { get; set; }

    private static string Segment(BookingsTab tab) => tab == BookingsTab.Stays ? "stays" : "travel";

    private async Task SwitchTab(int index)
    {
        var tab = index == 0 ? BookingsTab.Stays : BookingsTab.Travel;
        if (OnTabSelected.HasDelegate)
        {
            await OnTabSelected.InvokeAsync(tab);
            return;
        }
        Nav.NavigateTo($"trips/{TripId}/bookings/{Segment(tab)}");
    }

    // Stay on the same tab, just for the other trip
    private async Task SwitchTrip(TripDto trip)
    {
        if (OnTripSelected.HasDelegate)
        {
            await OnTripSelected.InvokeAsync(trip);
            return;
        }
        State.Select(trip.Id);
        Nav.NavigateTo($"trips/{trip.Id}/bookings/{Segment(Tab)}");
    }
}
