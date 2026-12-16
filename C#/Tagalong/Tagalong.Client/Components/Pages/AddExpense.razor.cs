using System.Globalization;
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

public partial class AddExpense : ComponentBase
{
    public AddExpense(IExpenseService expenseService, ITripService tripService, SelectedTripState state, CurrentUser currentUser, NavigationManager navigation)
    {
        ExpenseService = expenseService;
        TripService = tripService;
        State = state;
        CurrentUser = currentUser;
        Navigation = navigation;
    }

    private readonly IExpenseService ExpenseService;
    private readonly ITripService TripService;
    private readonly SelectedTripState State;
    private readonly CurrentUser CurrentUser;
    private readonly NavigationManager Navigation;

    [Parameter] public int TripId { get; set; }

    private List<TripDto> trips = new();
    private List<UserSummaryDto> members = new();
    private ExpenseFormModel form = new();

    private bool loading = true;
    private string? loadError;

    private bool saving;
    private string? saveError;

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // Runs on first load AND when the TripSwitcher changes the route to another trip
    protected override async Task OnParametersSetAsync()
    {
        loading = true;
        loadError = null;
        saveError = null;
        form = new ExpenseFormModel();

        try
        {
            // There is no "get one trip" call, so we load my trips and pick this one.
            // If it isn't in the list, I'm not a member (or it doesn't exist).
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

            // Defaults: I paid, and it's split between everyone on the trip.
            form.PaidBy = CurrentUser.Id;
            form.ParticipantIds = members.Select(m => m.Id).ToList();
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
        State.Select(trip.Id);
        Navigation.NavigateTo($"/trips/{trip.Id}/budget/expenses/new");
    }

    private string DisplayName(UserSummaryDto member) =>
        member.Id == CurrentUser.Id ? $"You ({member.Name})" : member.Name;

    // ---- The amount is ----

    // SegmentedControl works with 0 (left) and 1 (right), the form with SplitType.
    // @bind-SelectedIndex reads through get and writes through set.
    private int SplitIndex
    {
        get => form.SplitType == SplitType.Total ? 0 : 1;
        set => form.SplitType = value == 0 ? SplitType.Total : SplitType.PerPerson;
    }

    // ---- Split between ----
    // Only a preview. The WebApi calculates the real shares (with øre rounding) when saving.

    private int PeopleCount => form.ParticipantIds.Count;

    private bool AllChecked => members.Count > 0 && PeopleCount == members.Count;

    // What one person pays, or null while there is no amount or nobody is ticked.
    private decimal? EachShare
    {
        get
        {
            if (form.Amount is not decimal amount || amount <= 0 || PeopleCount == 0)
                return null;

            return form.SplitType == SplitType.Total ? amount / PeopleCount : amount;
        }
    }

    // The mockup shows whole kroner: 620 / 3 = "207 kr"
    private decimal? RoundedShare => EachShare is decimal share
        ? Math.Round(share, 0, MidpointRounding.AwayFromZero)
        : null;

    private decimal? Total => form.SplitType == SplitType.Total
        ? form.Amount
        : form.Amount * PeopleCount;

    private void SetParticipant(int userId, bool isChecked)
    {
        if (isChecked && !form.ParticipantIds.Contains(userId))
            form.ParticipantIds.Add(userId);
        else if (!isChecked)
            form.ParticipantIds.Remove(userId);
    }

    private void ToggleAll()
    {
        form.ParticipantIds = AllChecked
            ? new List<int>()
            : members.Select(m => m.Id).ToList();
    }

    // ---- Saving ----

    private async Task SaveAsync()
    {
        saving = true;
        saveError = null;

        try
        {
            await ExpenseService.CreateExpenseAsync(TripId, form.ToRequest());
            Navigation.NavigateTo($"/trips/{TripId}/budget");
        }
        catch (Exception)
        {
            saveError = "We couldn't add the expense. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
}
