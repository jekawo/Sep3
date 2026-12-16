using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

public partial class EditTrip : ComponentBase
{
    public EditTrip(ITripService tripService, CurrentUser me, SelectedTripState state, NavigationManager navigation)
    {
        TripService = tripService;
        Me = me;
        State = state;
        Navigation = navigation;
    }

    private readonly ITripService TripService;
    private readonly CurrentUser Me;
    private readonly SelectedTripState State;
    private readonly NavigationManager Navigation;

    [Parameter] public int TripId { get; set; }

    private TripRequest request = new();

    private bool loading = true;
    private bool tripFound;
    private bool saving;
    private bool deleting;
    private bool showDeleteDialog;
    private bool isOrganizer;
    private string tripName = "";
    private string? error;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            List<TripDto> trips = await TripService.GetMyTripsAsync();

            TripDto? trip = trips.FirstOrDefault(t => t.Id == TripId);

            if (trip is null)
            {
                error = "Trip not found.";
                return;
            }

            request = new TripRequest
            {
                Name = trip.Name,
                Destination = trip.Destination,
                StartDate = trip.StartDate,
                EndDate = trip.EndDate,
                Budget = trip.Budget
            };

            tripName = trip.Name;
            isOrganizer = trip.OrganizerId == Me.Id;
            tripFound = true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            error = "We couldn't load your trip. Try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private async Task DeleteTripAsync()
    {
        showDeleteDialog = false;
        deleting = true;
        error = null;

        try
        {
            await TripService.DeleteTripAsync(TripId);
            State.Forget(TripId);
            Navigation.NavigateTo("/trips");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            error = "We couldn't delete your trip. Try again.";
        }
        finally
        {
            deleting = false;
        }
    }

    private async Task UpdateTripAsync()
    {
        saving = true;
        error = null;

        try
        {
            await TripService.UpdateTripAsync(TripId, request);
            Navigation.NavigateTo("/trips");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            error = "We couldn't update your trip. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
}
