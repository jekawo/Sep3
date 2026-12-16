using System.Net;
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
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Pages;

public partial class Emergency : ComponentBase, IDisposable
{
    public Emergency(LiveUpdateService live, IEmergencyContactService emergencyService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav)
    {
        Live = live;
        EmergencyService = emergencyService;
        TripService = tripService;
        State = state;
        Me = me;
        Nav = nav;
    }

    private readonly LiveUpdateService Live;
    private readonly IEmergencyContactService EmergencyService;
    private readonly ITripService TripService;
    private readonly SelectedTripState State;
    private readonly CurrentUser Me;
    private readonly NavigationManager Nav;

    protected override void OnInitialized() => Live.Updated += OnLiveUpdated;

    // Someone else changed the trip: fetch again. Updates for another trip are not ours.
    private void OnLiveUpdated(long tripId, global::Tagalong.Contracts.LiveScope? scope)
    {
        if (TripId is int shown && tripId != 0 && tripId != shown)
            return;

        _ = InvokeAsync(async () =>
        {
            await LoadAsync(silent: true);
            StateHasChanged();
        });
    }

    public void Dispose() => Live.Updated -= OnLiveUpdated;

    [Parameter]
    public int? TripId { get; set; }

    private List<TripDto> trips = new();
    private TripEmergencyContactsResponse? contacts;

    private bool loading = true;
    private bool noTrips;
    private bool requiresLogin;
    private string? error;

    private int loadVersion;

    protected override Task OnParametersSetAsync()
        => LoadAsync();

    private async Task LoadAsync(bool silent = false)
    {
        int version = ++loadVersion;

        // A refresh after a live update keeps showing what is there until the new data arrives.
        if (!silent)
        {
            loading = true;
            contacts = null;
            error = null;
        }
        noTrips = false;
        requiresLogin = false;

        int? redirectToTripId = null;

        try
        {
            if (Me.Id == 0)
            {
                trips.Clear();
                requiresLogin = true;
                return;
            }

            var loadedTrips = await TripService.GetMyTripsAsync();

            if (version != loadVersion)
                return;

            trips = loadedTrips;
            State.UpdateTrips(trips);

            if (TripId is not int tripId)
            {
                if (State.SelectedTripId is int selectedId)
                    redirectToTripId = selectedId;
                else
                    noTrips = true;
            }
            else if (!trips.Any(t => t.Id == tripId))
            {
                error = "You don't have access to this trip.";
            }
            else
            {
                var response =
                    await EmergencyService.GetByTripAsync(tripId);

                if (version != loadVersion)
                    return;

                contacts = response;

                if (State.SelectedTripId != tripId)
                    State.Select(tripId);
            }
        }
        catch (HttpRequestException ex)
        {
            if (version != loadVersion || silent)
                return;

            contacts = null;

            if (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                trips.Clear();
                requiresLogin = true;
            }
            else if (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                error = "You don't have access to this trip.";
            }
            else if (ex.StatusCode == HttpStatusCode.NotFound)
            {
                error = "We couldn't find this trip.";
            }
            else
            {
                error = "We couldn't load emergency contacts. Try again.";
            }
        }
        catch (Exception)
        {
            if (version == loadVersion && !silent)
            {
                contacts = null;
                error = "We couldn't load emergency contacts. Try again.";
            }
        }
        finally
        {
            if (version == loadVersion)
                loading = false;
        }

        if (version == loadVersion &&
            redirectToTripId is int id)
        {
            Nav.NavigateTo(
                $"trips/{id}/emergency",
                replace: true);
        }
    }

    private void SwitchTrip(TripDto trip)
    {
        State.Select(trip.Id);
        Nav.NavigateTo($"trips/{trip.Id}/emergency");
    }
}
