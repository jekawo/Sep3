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
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Components.Pages;

public partial class EditStay : ComponentBase
{
    public EditStay(IStayBookingService stayBookingService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav, IFileClientService fileService)
    {
        StayBookingService = stayBookingService;
        TripService = tripService;
        State = state;
        Me = me;
        Nav = nav;
        FileService = fileService;
    }

    private readonly IStayBookingService StayBookingService;
    private readonly ITripService TripService;
    private readonly SelectedTripState State;
    private readonly CurrentUser Me;
    private readonly NavigationManager Nav;
    private readonly IFileClientService FileService;

    [Parameter]
    public int TripId { get; set; }

    [Parameter]
    public int StayId { get; set; }

    private UpdateStayBookingRequest request = new();

    private List<TripDto> trips = new();
    private List<UserSummaryDto> members = new();
    private List<BookingAttachmentDto> existingFiles = new();
    private readonly List<BookingAttachmentDto> removedFiles = new();
    private List<PendingFile> pendingFiles = new();

    private bool loading = true;
    private bool saving;
    private bool deleting;
    private bool showDeleteDialog;

    private string? loadError;
    private string? saveError;

    private string ListHref => $"trips/{TripId}/bookings/stays";

    protected override async Task OnParametersSetAsync()
    {
        existingFiles.Clear();
        removedFiles.Clear();
        pendingFiles.Clear();
        
        loading = true;
        loadError = null;
        saveError = null;
        showDeleteDialog = false;

        try
        {
            var tripsTask = TripService.GetMyTripsAsync();

            var stayTask = StayBookingService.GetStayBookingAsync(
                TripId, StayId);

            await Task.WhenAll(tripsTask, stayTask);

            trips = tripsTask.Result;
            State.UpdateTrips(trips);

            var trip = trips.FirstOrDefault(t => t.Id == TripId);
            var stay = stayTask.Result;

            if (trip is null || stay is null)
            {
                loadError = "We couldn't find this stay.";
                return;
            }

            if (!EditRules.CanEdit(Me.Id, stay.CreatedBy.Id, stay.CreatedBy.IsDeleted))
            {
                loadError = "Only the person who added this stay can change it.";
                return;
            }

            if (State.SelectedTripId != TripId)
                State.Select(TripId);

            members = trip.Participants;

            request = new UpdateStayBookingRequest
            {
                Name = stay.Name,
                Address = stay.Address,
                CheckIn = stay.CheckIn,
                CheckOut = stay.CheckOut,
                Reference = stay.Reference,
                Price = stay.Price,
                Comment = stay.Comment,
                GuestIds = stay.Guests
                    .Select(guest => (long)guest.Id)
                    .ToList()
            };
            existingFiles = await FileService.GetForBookingAsync(
                "stay", StayId);
        }
        catch (Exception)
        {
            loadError = "We couldn't load the stay. Try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private void SwitchTrip(TripDto trip)
    {
        State.Select(trip.Id);

        Nav.NavigateTo($"trips/{trip.Id}/bookings/stays");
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
            await StayBookingService.UpdateStayBookingAsync(
                TripId, StayId, request);

            // Delete attachments marked for removal.
            foreach (var file in removedFiles.ToList())
            {
                await FileService.DeleteAsync(
                    "stay", StayId, file.Id);

                removedFiles.Remove(file);
            }

            // Upload new attachments.
            foreach (var file in pendingFiles.ToList())
            {
                var uploaded = await FileService.UploadAsync(
                    "stay",
                    StayId,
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
            await StayBookingService.DeleteStayBookingAsync(
                TripId,
                StayId
            );

            Nav.NavigateTo(ListHref);
        }
        catch (Exception)
        {
            saveError = "We couldn't delete the stay. Try again.";
        }
        finally
        {
            deleting = false;
        }
    }
}
