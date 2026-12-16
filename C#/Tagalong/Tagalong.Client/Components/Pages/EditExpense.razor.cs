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

public partial class EditExpense : ComponentBase
{
    public EditExpense(IExpenseService expenseService, ITripService tripService, SelectedTripState state, CurrentUser currentUser, NavigationManager navigation)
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
    [Parameter] public long ExpenseId { get; set; }

    private List<UserSummaryDto> members = new();
    private ExpenseFormModel form = new();

    private bool loading = true;
    private string? loadError;

    private bool saving;
    private string? saveError;

    private static readonly CultureInfo Culture =
        CultureInfo.InvariantCulture;

    protected override async Task OnParametersSetAsync()
    {
        loading = true;
        loadError = null;
        saveError = null;
        form = new ExpenseFormModel();

        try
        {
            var trips = await TripService.GetMyTripsAsync();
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

            var expense = await ExpenseService.GetExpenseByIdAsync(
                TripId, ExpenseId);

            if (!ExpenseBalances.CanEdit(expense, CurrentUser.Id))
            {
                loadError = "You do not have access to edit this expense.";
                return;
            }

            form.Title = expense.Title;
            originalTitle = expense.Title;
            originalAmount = expense.Amount;
            form.SplitType = expense.SplitType;
            form.Date = expense.Date;
            form.PaidBy = (int)expense.PaidBy.Id;

            form.ParticipantIds = expense.Shares
                .Select(share => (int)share.Participant.Id)
                .ToList();

            form.Amount = expense.SplitType == SplitType.PerPerson
                && expense.Shares.Count > 0
                    ? expense.Amount / expense.Shares.Count
                    : expense.Amount;
        }
        catch (Exception)
        {
            loadError = "We couldn't load the expense. Try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private string DisplayName(UserSummaryDto member) =>
        member.Id == CurrentUser.Id
            ? $"You ({member.Name})"
            : member.Name;

    private int SplitIndex
    {
        get => form.SplitType == SplitType.Total ? 0 : 1;
        set => form.SplitType = value == 0
            ? SplitType.Total
            : SplitType.PerPerson;
    }

    private int PeopleCount => form.ParticipantIds.Count;

    private bool AllChecked =>
        members.Count > 0 && PeopleCount == members.Count;

    private decimal? EachShare
    {
        get
        {
            if (form.Amount is not decimal amount ||
                amount <= 0 || PeopleCount == 0)
                return null;

            return form.SplitType == SplitType.Total
                ? amount / PeopleCount
                : amount;
        }
    }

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

    private async Task SaveAsync()
    {
        saving = true;
        saveError = null;

        try
        {
            await ExpenseService.UpdateExpenseAsync(
                TripId, ExpenseId, form.ToUpdateRequest());

            Navigation.NavigateTo($"/trips/{TripId}/budget");
        }
        catch (Exception)
        {
            saveError = "We couldn't update the expense. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
    
    private void OpenDeleteDialog()
    {
        showDeleteDialog = true;
    }

    private void CloseDeleteDialog()
    {
        showDeleteDialog = false;
    }

    private async Task DeleteAsync()
    {
        if (deleting || saving)
            return;

        deleting = true;
        showDeleteDialog = false;
        saveError = null;

        try
        {
            await ExpenseService.DeleteExpenseAsync(TripId, ExpenseId);

            Navigation.NavigateTo($"/trips/{TripId}/budget");
        }
        catch (Exception)
        {
            saveError = "We couldn't delete the expense. Try again.";
        }
        finally
        {
            deleting = false;
        }
    }
    
    private bool showDeleteDialog;
    private bool deleting;

    private string originalTitle = string.Empty;
    private decimal originalAmount;

    private string DeleteMessage =>
        $"'{originalTitle}' ({originalAmount:0.##} kr) will be removed for everyone in the split, and balances will update. This can't be undone.";
}
