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
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Pages;

public partial class Budget : ComponentBase, IDisposable
{
    public Budget(LiveUpdateService live, IBudgetService budgetService, IExpenseService expenseService, ITripService tripService, SelectedTripState state, CurrentUser me, NavigationManager nav)
    {
        Live = live;
        BudgetService = budgetService;
        ExpenseService = expenseService;
        TripService = tripService;
        State = state;
        Me = me;
        Nav = nav;
    }

    private readonly LiveUpdateService Live;
    private readonly IBudgetService BudgetService;
    private readonly IExpenseService ExpenseService;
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

    // null when the page is opened as "/budget" – then we redirect to the selected trip
    [Parameter] public int? TripId { get; set; }

    private List<TripDto> trips = new();
    private BudgetSummaryDto? summary;
    private BudgetFormModel form = new();

    private bool loading = true;
    private bool notFound;
    private bool noTrips;
    private string? error;

    private bool showForm;
    private bool saving;
    private string? formError;

    // Expenses, split the way the page shows them
    private const int PersonalPreviewCount = 3;
    private List<ExpenseResponse> personal = new();
    private List<ExpenseBalances.PersonBalance> balances = new();
    private bool showAllPersonal;

    private IEnumerable<ExpenseResponse> VisiblePersonal =>
        showAllPersonal ? personal : personal.Take(PersonalPreviewCount);

    // The API leaves the budget out when none is set. A budget of 0 is a budget.
    private bool HasBudget => summary?.Budget is not null;

    // Runs on first load AND when the route changes to another trip (TripSwitcher)
    protected override async Task OnParametersSetAsync() => await LoadAsync();

    private async Task LoadAsync(bool silent = false)
    {
        // A refresh after a live update keeps showing what is there until the new data arrives.
        if (!silent)
        {
            loading = true;
            error = null;
            summary = null;
            showForm = false;
            showAllPersonal = false;
            personal = new();
            balances = new();
        }
        notFound = false;
        noTrips = false;
        int? redirectToTripId = null;
        try
        {
            trips = await TripService.GetMyTripsAsync();
            State.UpdateTrips(trips);

            if (TripId is not int tripId)
            {
                // "/budget": find the selected (or soonest) trip and go to its budget
                if (State.SelectedTripId is int selectedId)
                    redirectToTripId = selectedId;
                else
                    noTrips = true;
                return;
            }

            var trip = trips.FirstOrDefault(t => t.Id == tripId);
            if (trip is null)
            {
                notFound = true;
                return;
            }

            // Make the trip we're looking at the selected one (so the Budget tab comes back here)
            if (State.SelectedTripId != tripId)
                State.Select(tripId);

            // Load both at the same time
            var summaryTask = BudgetService.GetBudgetSummaryAsync(tripId);
            var expensesTask = ExpenseService.GetExpensesAsync(tripId);
            await Task.WhenAll(summaryTask, expensesTask);

            summary = summaryTask.Result;
            personal = ExpenseBalances.PersonalPayments(expensesTask.Result, Me.Id);
            balances = ExpenseBalances.WithOthers(expensesTask.Result, trip.Participants, Me.Id);
        }
        catch (Exception)
        {
            if (!silent)
                error = "We couldn't load the budget. Check your connection and try again.";
        }
        finally
        {
            loading = false;
        }

        // Outside the try: during prerendering NavigateTo works by throwing, and catch (Exception) would swallow it
        if (redirectToTripId is int id)
            Nav.NavigateTo($"trips/{id}/budget", replace: true);
    }

    private void SwitchTrip(TripDto trip)
    {
        State.Select(trip.Id);
        Nav.NavigateTo($"trips/{trip.Id}/budget");
    }

    private void EditExpense(ExpenseResponse expense) =>
        Nav.NavigateTo($"trips/{TripId}/budget/expenses/{expense.Id}/edit");

    private void OpenForm()
    {
        form = new BudgetFormModel { Amount = summary?.Budget is { } budget ? (decimal)budget : null };
        formError = null;
        showForm = true;
    }

    private void CloseForm() => showForm = false;

    private Task SaveAsync() => SetBudgetAsync(form.Amount);

    private Task RemoveAsync() => SetBudgetAsync(null);

    private async Task SetBudgetAsync(decimal? budget)
    {
        if (saving || TripId is not int tripId) return;
        saving = true;
        formError = null;
        try
        {
            await BudgetService.SetBudgetAsync(tripId, budget);
            summary = await BudgetService.GetBudgetSummaryAsync(tripId);
            showForm = false;
        }
        catch (Exception)
        {
            formError = "We couldn't save your budget. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
}
