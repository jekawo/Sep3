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

public partial class EditTravel : ComponentBase
{
    public EditTravel(ITravelBookingService travelService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav, IFileClientService fileService)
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
    [Parameter] public int TravelId { get; set; }

    private List<TripDto> trips = new();
    private List<UserSummaryDto> members = new();
    private TravelFormModel form = new();

    private List<BookingAttachmentDto> existingFiles = new();
    private readonly List<BookingAttachmentDto> removedFiles = new();
    
    private List<PendingFile> pendingFiles = new();

    private bool loading = true;
    private string? loadError;
    private bool saving;
    private bool deleting;
    private string? saveError;
    private bool showDeleteDialog;

    private string ListHref => $"trips/{TripId}/bookings/travel";

    protected override async Task OnParametersSetAsync()
    {
        loading = true;
        loadError = null;
        saveError = null;
        removedFiles.Clear();
        pendingFiles = new List<PendingFile>();

        try
        {
            var tripsTask = TripService.GetMyTripsAsync();
            var travelTask = TravelService.GetTravelBookingAsync(TripId, TravelId);
            await Task.WhenAll(tripsTask, travelTask);

            trips = tripsTask.Result;
            State.UpdateTrips(trips);

            var trip = trips.FirstOrDefault(t => t.Id == TripId);
            var travel = travelTask.Result;
            if (trip is null || travel is null)
            {
                loadError = "We couldn't find this travel.";
                return;
            }

            // Only the person who added it can change it, or anyone once they have deleted their account.
            // The API refuses it too – this just says so
            // before the form is filled in (e.g. when someone opens the /edit link directly).
            if (!EditRules.CanEdit(Me.Id, travel.CreatedBy.Id, travel.CreatedBy.IsDeleted))
            {
                loadError = "Only the person who added this travel can change it.";
                return;
            }

            if (State.SelectedTripId != TripId)
                State.Select(TripId);

            members = trip.Participants;
            form = TravelFormModel.FromTravel(travel);
            existingFiles = await FileService.GetForBookingAsync(
                "travel", TravelId);
        }
        catch (Exception)
        {
            loadError = "We couldn't load the travel. Try again.";
        }
        finally
        {
            loading = false;
        }
    }

    // A booking belongs to one trip, so picking another trip goes to that trip's travel list.
    private void SwitchTrip(TripDto trip)
    {
        State.Select(trip.Id);
        Nav.NavigateTo($"trips/{trip.Id}/bookings/travel");
    }

    // Marks an existing attachment for deletion when saving.
    private void RemoveExistingFile(BookingAttachmentDto file)
    {
        if (saving || deleting)
            return;

        existingFiles.Remove(file);
        removedFiles.Add(file);
    }

    private async Task SaveAsync()
    {
        if (saving || deleting)
            return;

        saving = true;
        saveError = null;

        try
        {
            await TravelService.UpdateTravelBookingAsync(
                TripId, TravelId, form.ToUpdateRequest());

            // Delete attachments marked for removal.
            foreach (var file in removedFiles.ToList())
            {
                await FileService.DeleteAsync(
                    "travel", TravelId, file.Id);

                removedFiles.Remove(file);
            }

            // Upload new attachments.
            foreach (var file in pendingFiles.ToList())
            {
                var uploaded = await FileService.UploadAsync(
                    "travel",
                    TravelId,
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
            saveError =
                "Some changes may have been saved. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    private async Task DeleteAsync()
    {
        showDeleteDialog = false;
        deleting = true;
        saveError = null;

        try
        {
            await TravelService.DeleteTravelBookingAsync(TripId, TravelId);
            Nav.NavigateTo(ListHref);
        }
        catch (Exception)
        {
            saveError = "We couldn't delete the travel. Try again.";
        }
        finally
        {
            deleting = false;
        }
    }
}
