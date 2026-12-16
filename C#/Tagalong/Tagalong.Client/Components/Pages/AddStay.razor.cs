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
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Components.Pages;

public partial class AddStay : ComponentBase
{
    public AddStay(IStayBookingService stayBookingService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav, IFileClientService fileService)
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

    private CreateStayBookingRequest request = new();

    private List<TripDto> trips = new();
    private List<UserSummaryDto> members = new();
    private List<PendingFile> pendingFiles = new();

// Keeps track of the booking if an attachment upload fails.
    private int? createdBookingId;

    private bool loading = true;
    private bool saving = false;

    private string? loadError;
    private string? saveError;

    private string ListHref => $"trips/{TripId}/bookings/stays";
    
    private List<BookingAttachmentDto> existingFiles = new();
    private readonly List<BookingAttachmentDto> removedFiles = new();

    protected override async Task OnParametersSetAsync()
    {
        loading = true;
        loadError = null;
        saveError = null;
        pendingFiles = new List<PendingFile>();
        createdBookingId = null;
        existingFiles.Clear();
        removedFiles.Clear();

        request = new();
        members = new();

        try
        {
            trips = await TripService.GetMyTripsAsync();
            State.UpdateTrips(trips);
            var trip = trips.FirstOrDefault(t => t.Id == TripId);
            if (trip is null)
            {
                loadError = "Trip not found.";
                return;
            }
            State.Select(TripId);
            members = trip.Participants;
        }
        catch (Exception)
        {
            loadError = "Could not load trip details.";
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
        Nav.NavigateTo($"trips/{trip.Id}/bookings/stays");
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
                var created = await StayBookingService
                    .CreateStayBookingAsync(TripId, request);

                createdBookingId = created.Id;
            }
            else
            {
                var updateRequest = new UpdateStayBookingRequest
                {
                    Name = request.Name,
                    Address = request.Address,
                    CheckIn = request.CheckIn,
                    CheckOut = request.CheckOut,
                    Reference = request.Reference,
                    Price = request.Price,
                    Comment = request.Comment,
                    GuestIds = request.GuestIds.ToList()
                };

                await StayBookingService.UpdateStayBookingAsync(
                    TripId,
                    createdBookingId.Value,
                    updateRequest);
            }

            // Delete attachments marked for removal.
            foreach (var file in removedFiles.ToList())
            {
                await FileService.DeleteAsync(
                    "stay", createdBookingId.Value, file.Id);

                removedFiles.Remove(file);
            }

// Upload pending attachments.
            foreach (var file in pendingFiles.ToList())
            {
                var uploaded = await FileService.UploadAsync(
                    "stay",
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
                ? "We couldn't create your stay. Try again."
                : "Your stay was created, but saving changes or files failed. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
}
