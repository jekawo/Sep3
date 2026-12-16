using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Pages;

public partial class InvitePeople : ComponentBase
{
    public InvitePeople(ITripService tripService, IInviteService inviteService, NavigationManager nav, IJSRuntime jS)
    {
        TripService = tripService;
        InviteService = inviteService;
        Nav = nav;
        JS = jS;
    }

    private readonly ITripService TripService;
    private readonly IInviteService InviteService;
    private readonly NavigationManager Nav;
    private readonly IJSRuntime JS;

    [Parameter] public int TripId { get; set; }

    private TripDto? trip;

    private string recipient = string.Empty;

    private List<DirectInviteResponse> sentInvites = new();

    private string? inviteLink;
    private DateTime? linkExpiry;

    private bool loading = true;
    private bool sending;
    private bool generating;
    private bool copied;

    private string? error;
    private string? message;

    protected override async Task OnParametersSetAsync()
    {
        recipient = string.Empty;
        sentInvites.Clear();
        inviteLink = null;
        linkExpiry = null;
        copied = false;
        message = null;

        await LoadTripAsync();
    }

    private async Task LoadTripAsync()
    {
        loading = true;
        error = null;
        trip = null;

        try
        {
            var trips = await TripService.GetMyTripsAsync();

            trip = trips.FirstOrDefault(t => t.Id == TripId);

            if (trip is null)
            {
                error = "Trip not found.";
            }
        }
        catch (Exception)
        {
            error = "Unable to load trip. Please try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private async Task SendInviteAsync()
    {
        if (sending || trip is null ||
            string.IsNullOrWhiteSpace(recipient))
            return;

        sending = true;
        error = null;
        message = null;

        try
        {
            var request = new CreateDirectInviteRequest
            {
                TripId = TripId,
                Recipients = new List<string>
                {
                    recipient.Trim()
                }
            };

            var invites =
                await InviteService.CreateDirectInviteAsync(request);

            sentInvites.AddRange(invites);

            recipient = string.Empty;

            message = invites.Count > 0
                ? "Invitation sent."
                : "No new invitation was created.";
        }
        // Not found, already on the trip, already invited, or the trip is over:
        // the WebApi says which.
        catch (Tagalong.Client.Helpers.ApiException e)
            when (e.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.Conflict)
        {
            error = e.Detail ?? "That person can't be invited.";
        }
        catch (HttpRequestException e)
            when (e.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            error = "Please enter a valid email or username.";
        }
        catch (Exception)
        {
            error = "Unable to send invitation. Please try again.";
        }
        finally
        {
            sending = false;
        }
    }

    private async Task GenerateLinkAsync()
    {
        if (generating || trip is null)
            return;

        generating = true;
        error = null;
        message = null;
        copied = false;

        try
        {
            var request = new CreateInviteLinkRequest
            {
                TripId = TripId
            };

            var invite =
                await InviteService.CreateInviteLinkAsync(request);

            inviteLink = Nav.ToAbsoluteUri(
                $"invite/{Uri.EscapeDataString(invite.Token)}"
            ).ToString();

            linkExpiry = invite.ExpiresAt;
        }
        catch (Exception)
        {
            error = "Unable to generate invitation link.";
        }
        finally
        {
            generating = false;
        }
    }

    private async Task CopyLinkAsync()
    {
        if (inviteLink is null)
            return;

        error = null;
        message = null;
        copied = false;

        try
        {
            await JS.InvokeVoidAsync(
                "navigator.clipboard.writeText",
                inviteLink);

            copied = true;
        }
        catch (JSException)
        {
            error = "Unable to copy link. Please copy it manually.";
        }
    }
}
