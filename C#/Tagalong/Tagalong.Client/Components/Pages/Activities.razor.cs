using Microsoft.AspNetCore.Components;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

/// <summary>A trip's activities, ordered by votes.</summary>
public partial class Activities : ComponentBase, IDisposable
{
    public Activities(LiveUpdateService live, IActivityService activityService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav)
    {
        Live = live;
        ActivityService = activityService;
        TripService = tripService;
        State = state;
        Me = me;
        Nav = nav;
    }

    private readonly LiveUpdateService Live;
    private readonly IActivityService ActivityService;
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

    // null when the page is opened as "/activities" – then we redirect to the selected trip
    [Parameter] public int? TripId { get; set; }

    private List<TripDto> trips = new();
    private List<ActivityDto> activities = new();
    private HashSet<int> overlapping = new();

    private bool loading = true;
    private bool notFound;
    private bool noTrips;
    private string? error;
    private int? votingId;          // the activity whose vote is being saved

    // Runs on first load AND when the route changes to another trip (TripSwitcher)
    protected override async Task OnParametersSetAsync() => await LoadAsync();

    private async Task LoadAsync(bool silent = false)
    {
        // A refresh after a live update keeps showing what is there until the new data arrives.
        if (!silent)
        {
            loading = true;
            error = null;
        }
        notFound = false;
        noTrips = false;
        int? redirectToTripId = null;
        try
        {
            if (TripId is not int tripId)
            {
                // "/activities": find the selected (or soonest) trip and go to its activities
                trips = await TripService.GetMyTripsAsync();
                State.UpdateTrips(trips);

                if (State.SelectedTripId is int selectedId)
                    redirectToTripId = selectedId;
                else
                    noTrips = true;
                return;
            }

            var tripsTask = TripService.GetMyTripsAsync();
            var activitiesTask = ActivityService.GetActivitiesAsync(tripId);
            await Task.WhenAll(tripsTask, activitiesTask);

            trips = tripsTask.Result;
            State.UpdateTrips(trips);

            if (!trips.Any(t => t.Id == tripId))
            {
                notFound = true;
                return;
            }

            // Make the trip we're looking at the selected one (so the Activities tab comes back here)
            if (State.SelectedTripId != tripId)
                State.Select(tripId);

            // Most votes first; ties by date and time; no date last
            activities = activitiesTask.Result
                .OrderByDescending(a => a.VoteCount)
                .ThenBy(a => a.Date is null)
                .ThenBy(a => a.Date)
                .ThenBy(a => a.StartTime)
                .ToList();

            overlapping = ActivityFormatting.FindOverlapping(activities);
        }
        catch (Exception)
        {
            if (!silent)
                error = "We couldn't load the activities. Check your connection and try again.";
        }
        finally
        {
            loading = false;
        }

        // Outside the try: during prerendering NavigateTo works by throwing, and catch (Exception) would swallow it
        if (redirectToTripId is int id)
            Nav.NavigateTo($"trips/{id}/activities", replace: true);
    }

    private void SwitchTrip(TripDto trip)
    {
        State.Select(trip.Id);
        Nav.NavigateTo($"trips/{trip.Id}/activities");
    }

    private void EditActivity(ActivityDto activity)
    {
        Nav.NavigateTo($"trips/{activity.TripId}/activities/{activity.Id}/edit");
    }

    // Set by the card's bin icon; the confirm dialog shows while it is set.
    private ActivityDto? activityToDelete;
    private bool deleting;

    private async Task DeleteActivityAsync()
    {
        if (deleting || activityToDelete is not ActivityDto activity) return;

        deleting = true;
        try
        {
            await ActivityService.DeleteActivityAsync(activity.TripId, activity.Id);

            activities.RemoveAll(a => a.Id == activity.Id);
            overlapping = ActivityFormatting.FindOverlapping(activities);
        }
        catch (Exception)
        {
            error = "The activity wasn't deleted. Try again.";
        }
        finally
        {
            deleting = false;
            activityToDelete = null;
        }
    }
    
    private async Task ToggleVoteAsync(ActivityDto activity)
    {
        if (votingId is not null) return;   // one vote at a time
        votingId = activity.Id;
        try
        {
            var hasVoted = (activity.Voters ?? new()).Any(v => v.Id == Me.Id);
            var updated = hasVoted
                ? await ActivityService.RemoveVoteAsync(activity.Id)
                : await ActivityService.VoteAsync(activity.Id);

            // Replace just this card. Order is NOT re-sorted, so the card doesn't jump away
            // under the user's finger – it re-sorts next time the page loads.
            var index = activities.FindIndex(a => a.Id == activity.Id);
            if (index >= 0) activities[index] = updated;
        }
        catch (Exception)
        {
            error = "Your vote wasn't saved. Try again.";
        }
        finally
        {
            votingId = null;
        }
    }
}
