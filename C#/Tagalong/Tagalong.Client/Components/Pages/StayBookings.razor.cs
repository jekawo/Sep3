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
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

public partial class StayBookings : ComponentBase, IDisposable
{
    public StayBookings(LiveUpdateService liveUpdates, ITripService tripService, SelectedTripState state, IStayBookingService stayBookingService, NavigationManager nav, CurrentUser me, IFileClientService fileService)
    {
        LiveUpdates = liveUpdates;
        TripService = tripService;
        State = state;
        StayBookingService = stayBookingService;
        Nav = nav;
        Me = me;
        FileService = fileService;
    }

    private readonly LiveUpdateService LiveUpdates;
    private readonly ITripService TripService;
    private readonly SelectedTripState State;
    private readonly IStayBookingService StayBookingService;
    private readonly NavigationManager Nav;
    private readonly CurrentUser Me;
    private readonly IFileClientService FileService;

    [Parameter]
    public int TripId { get; set; }

    private List<TripDto> trips = new();
    private List<StayBookingDto> stays = new();
    private bool loading = true;
    private bool notFound;
    private string? error;
    private string AddHref => $"trips/{TripId}/bookings/stays/new";
    protected override async Task OnParametersSetAsync() => await LoadAsync();
    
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
                "stay", bookingId);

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
    
    private async Task LoadAsync()
    {
        CloseFiles();
        
        loading = true;
        notFound = false;
        error = null;
        stays = new();

        try
        {
            trips = await TripService.GetMyTripsAsync();

            State.UpdateTrips(trips);

            if (!trips.Any(t => t.Id == TripId))
            {
                notFound = true;
                return;
            }

            if (State.SelectedTripId != TripId)
                State.Select(TripId);
            stays = await StayBookingService.GetStayBookingsAsync(TripId);
        }
        catch (Exception)
        {
            error = "Could not load stay bookings.";
        }
        finally
        {
            loading = false;
        }
    }

    private void Edit(StayBookingDto stay)
    {
        Nav.NavigateTo(
            $"trips/{stay.TripId}/bookings/stays/{stay.Id}/edit"
        );
    }
    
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
