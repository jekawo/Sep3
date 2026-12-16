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
