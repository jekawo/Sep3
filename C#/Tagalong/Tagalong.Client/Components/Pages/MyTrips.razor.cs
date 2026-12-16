using System.Net.Http.Json;
using System.Security.Claims;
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

public partial class MyTrips : ComponentBase, IDisposable
{
    public MyTrips(CustomAuthStateProvider authStateProvider, ITripService tripService, IInviteService inviteService, SelectedTripState state, LiveUpdateService live)
    {
        AuthStateProvider = authStateProvider;
        TripService = tripService;
        InviteService = inviteService;
        State = state;
        Live = live;
    }

    private readonly CustomAuthStateProvider AuthStateProvider;
    private readonly ITripService TripService;
    private readonly IInviteService InviteService;
    private readonly SelectedTripState State;
    private readonly LiveUpdateService Live;

    private List<TripDto> trips = new();
    private List<PendingInviteResponse> invites = new();
    private bool loading = true;
    private string? error;
    private int currentUserId;

    protected override async Task OnInitializedAsync()
    {
        State.OnChange += HandleStateChanged;
        Live.Updated += OnLiveUpdated;
        Live.UserUpdated += OnUserUpdated;
        await LoadAsync();
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var userId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        int.TryParse(userId, out currentUserId);
    }

    // Someone else changed a trip, or the invites: fetch again.
    private void OnLiveUpdated(long tripId, global::Tagalong.Contracts.LiveScope? scope) =>
        _ = InvokeAsync(async () =>
        {
            await LoadAsync(silent: true);
            StateHasChanged();
        });

    private async Task LoadAsync(bool silent = false)
    {
        // A refresh after a live update keeps showing what is there until the new data arrives.
        if (!silent)
        {
            loading = true;
            error = null;
        }
        try
        {
            // Load both at the same time. The trip overview always asks the API, so new trips
            // and new members show up here (and refresh the list the other pages use).
            var tripsTask = TripService.GetMyTripsAsync(refresh: true);
            var invitesTask = InviteService.GetPendingInvitesAsync();
            await Task.WhenAll(tripsTask, invitesTask);

            trips = tripsTask.Result;
            invites = invitesTask.Result;
            State.UpdateTrips(trips);
        }
        catch (Exception)
        {
            if (!silent)
                error = "We couldn't load your trips. Check your connection and try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private async Task DeclineAsync(PendingInviteResponse invite)
    {
        try
        {
            await InviteService.DeclineAsync(invite.Id);
            invites.Remove(invite);
        }
        catch (Exception)
        {
            error = "We couldn't decline the invite. Try again.";
        }
    }

    private void HandleStateChanged() => InvokeAsync(StateHasChanged);

    // New invites, or a change to the trips this user is in from another device.
    private void OnUserUpdated(global::Tagalong.Contracts.UserScope scope) =>
        _ = InvokeAsync(async () =>
        {
            await LoadAsync(silent: true);
            StateHasChanged();
        });

    public void Dispose()
    {
        Live.UserUpdated -= OnUserUpdated;
        State.OnChange -= HandleStateChanged;
        Live.Updated -= OnLiveUpdated;
    }
}
