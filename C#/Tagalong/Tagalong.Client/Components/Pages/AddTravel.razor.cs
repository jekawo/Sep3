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

public partial class AddTravel : ComponentBase
{
    public AddTravel(ITravelBookingService travelService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav, IFileClientService fileService)
    {
        TravelService = travelService;
        TripService = tripService;
        State = state;
        Me = me;
        Nav = nav;
        FileService = fileService;
    }

    private readonly ITravelBookingService TravelService;
    private readonly ITripService TripService;
    private readonly SelectedTripState State;
    private readonly CurrentUser Me;
    private readonly NavigationManager Nav;
    private readonly IFileClientService FileService;

    [Parameter] public int TripId { get; set; }

    private List<TripDto> trips = new();
    private List<UserSummaryDto> members = new();
    private TravelFormModel form = new();
    private List<PendingFile> pendingFiles = new();

    private bool loading = true;
    private string? loadError;
    private bool saving;
    private string? saveError;
    // Keeps track of the booking if an attachment upload fails.
    private int? createdBookingId;

    private string ListHref => $"trips/{TripId}/bookings/travel";
    private List<BookingAttachmentDto> existingFiles = new();
    private readonly List<BookingAttachmentDto> removedFiles = new();

    // Runs on first load AND when the TripSwitcher changes the route to another trip
    protected override async Task OnParametersSetAsync()
    {
        loading = true;
        loadError = null;
        saveError = null;
        existingFiles.Clear();
        removedFiles.Clear();
        form = new TravelFormModel();
        pendingFiles = new List<PendingFile>();
        createdBookingId = null;

        try
        {
            // There is no "get one trip" call, so we load my trips and pick this one.
            trips = await TripService.GetMyTripsAsync();
            State.UpdateTrips(trips);

            var trip = trips.FirstOrDefault(t => t.Id == TripId);
            if (trip is null)
            {
                loadError = "We couldn't find this trip.";
                return;
            }

            if (State.SelectedTripId != TripId)
                State.Select(TripId);

            members = trip.Participants;

            // Defaults: everyone travels, on the first day of the trip.
            form.TravellerIds = members.Select(m => m.Id).ToList();
            form.Date = trip.StartDate;
        }
        catch (Exception)
        {
            loadError = "We couldn't load the trip. Try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private void SwitchTrip(TripDto trip)
    {
        if (saving)
            return;
        
        State.Select(trip.Id);
        Nav.NavigateTo($"trips/{trip.Id}/bookings/travel/new");
    }
    
    // Marks an uploaded attachment for removal.
    private void RemoveExistingFile(BookingAttachmentDto file)
    {
        if (saving)
            return;

        existingFiles.Remove(file);
        removedFiles.Add(file);
    }

    private async Task SaveAsync()
    {
        if (saving)
            return;

        saving = true;
        saveError = null;

        try
        {
            // Create the booking only once.
            if (createdBookingId is null)
            {
                var created = await TravelService
                    .CreateTravelBookingAsync(
                        TripId, form.ToRequest());

                createdBookingId = created.Id;
            }
            else
            {
                await TravelService.UpdateTravelBookingAsync(
                    TripId,
                    createdBookingId.Value,
                    form.ToUpdateRequest());
            }

            // Delete attachments marked for removal.
            foreach (var file in removedFiles.ToList())
            {
                await FileService.DeleteAsync(
                    "travel", createdBookingId.Value, file.Id);

                removedFiles.Remove(file);
            } 
            
            // Upload pending attachments.
            foreach (var file in pendingFiles.ToList())
            {
                var uploaded = await FileService.UploadAsync(
                    "travel",
                    createdBookingId.Value,
                    file.Name,
                    file.ContentType,
                    file.Content);

                pendingFiles.Remove(file);
                existingFiles.Add(uploaded);
            }

            Nav.NavigateTo(ListHref);
        }
        catch (Exception)
        {
            saveError = createdBookingId is null
                ? "We couldn't add the travel. Try again."
                : "Your travel was created, but saving changes or files failed. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
}
