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
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

public partial class TravelBookings : ComponentBase, IDisposable
{
    public TravelBookings(LiveUpdateService liveUpdates, ITravelBookingService travelService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav, IFileClientService fileService)
    {
        LiveUpdates = liveUpdates;
        TravelService = travelService;
        TripService = tripService;
        State = state;
        Me = me;
        Nav = nav;
        FileService = fileService;
    }

    private readonly LiveUpdateService LiveUpdates;
    private readonly ITravelBookingService TravelService;
    private readonly ITripService TripService;
    private readonly SelectedTripState State;
    private readonly CurrentUser Me;
    private readonly NavigationManager Nav;
    private readonly IFileClientService FileService;

    // null when the page is opened as "/bookings" – then we redirect to the selected trip
    [Parameter] public int? TripId { get; set; }

    private List<TripDto> trips = new();
    private List<IGrouping<DateOnly, TravelBookingDto>> days = new();

    private bool loading = true;
    private bool notFound;
    private bool noTrips;
    private string? error;

    private string AddHref => $"trips/{TripId}/bookings/travel/new";
    
    private bool showFilesModal;
    private bool loadingFiles;
    private string? filesError;
    private long? selectedFilesBookingId;
    private int filesRequestVersion;

    private List<BookingAttachmentDto> bookingFiles = new();

// Loads attachment metadata when the files modal is opened.
    private async Task ShowFilesAsync(long bookingId)
    {
        int requestVersion = ++filesRequestVersion;

        selectedFilesBookingId = bookingId;
        showFilesModal = true;
        loadingFiles = true;
        filesError = null;
        bookingFiles = new();

        try
        {
            var files = await FileService.GetForBookingAsync(
                "travel", bookingId);

            // Ignore outdated responses.
            if (requestVersion == filesRequestVersion)
                bookingFiles = files;
        }
        catch (Exception)
        {
            if (requestVersion == filesRequestVersion)
            {
                filesError =
                    "We couldn't load the attachments. Try again.";
            }
        }
        finally
        {
            if (requestVersion == filesRequestVersion)
                loadingFiles = false;
        }
    }

    private void CloseFiles()
    {
        // Invalidate any outstanding file request.
        filesRequestVersion++;

        showFilesModal = false;
        loadingFiles = false;
        selectedFilesBookingId = null;
        filesError = null;
        bookingFiles = new();
    }

    // Runs on first load AND when the route changes to another trip (TripSwitcher)
    protected override async Task OnParametersSetAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        CloseFiles();
        
        loading = true;
        notFound = false;
        noTrips = false;
        error = null;
        int? redirectToTripId = null;
        try
        {
            if (TripId is not int tripId)
            {
                // "/bookings": find the selected (or soonest) trip and go to its travel
                trips = await TripService.GetMyTripsAsync();
                State.UpdateTrips(trips);

                if (State.SelectedTripId is int selectedId)
                    redirectToTripId = selectedId;
                else
                    noTrips = true;
                return;
            }

            var tripsTask = TripService.GetMyTripsAsync();
            var travelTask = TravelService.GetTravelBookingsAsync(tripId);
            await Task.WhenAll(tripsTask, travelTask);

            trips = tripsTask.Result;
            State.UpdateTrips(trips);

            if (!trips.Any(t => t.Id == tripId))
            {
                notFound = true;
                return;
            }

            // Make the trip we're looking at the selected one (so the Bookings tab comes back here)
            if (State.SelectedTripId != tripId)
                State.Select(tripId);

            days = TravelFormatting.GroupByDay(travelTask.Result);
        }
        catch (Exception)
        {
            error = "We couldn't load the travel plans. Check your connection and try again.";
        }
        finally
        {
            loading = false;
        }

        // Outside the try: during prerendering NavigateTo works by throwing, and catch (Exception) would swallow it
        if (redirectToTripId is int id)
            Nav.NavigateTo($"trips/{id}/bookings/travel", replace: true);
    }

    private void Edit(TravelBookingDto travel) =>
        Nav.NavigateTo($"trips/{travel.TripId}/bookings/travel/{travel.Id}/edit");
    
    protected override void OnInitialized()
    {
        LiveUpdates.Updated += OnLiveUpdated;
        LiveUpdates.RemovedFromTrip += OnRemovedFromTrip;
    }
    
    // Refreshes the open files modal when attachments change.
    private void OnLiveUpdated(long tripId, LiveScope? scope)
    {
        _ = InvokeAsync(async () =>
        {
            if (tripId != 0 && tripId != TripId)
                return;

            if (!showFilesModal ||
                selectedFilesBookingId is not long bookingId)
                return;

            if (scope == LiveScope.Attachments ||
                scope == LiveScope.Trip ||
                scope is null)
            {
                await ShowFilesAsync(bookingId);

                StateHasChanged();
            }
        });
    }
    
    private void OnRemovedFromTrip(long tripId)
    {
        _ = InvokeAsync(() =>
        {
            if (tripId == TripId)
            {
                CloseFiles();
                StateHasChanged();
            }
        });
    }
    public void Dispose()
    {
        LiveUpdates.Updated -= OnLiveUpdated;
        LiveUpdates.RemovedFromTrip -= OnRemovedFromTrip;

        CloseFiles();
    }
}
