using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;
using WebApi.Services.Splitting;

namespace WebApi.Services;

// The budget rules live here, in the logic tier. The data server only checks that the caller
// is a member of the trip and saves the expense with the shares worked out here.
public class ExpenseService(IExpenseGateway expenses, ITripGateway trips)
    : IExpenseService
{
    // One strategy per split type. A new way to split (percentages, custom amounts) is a new
    // ISplitStrategy class plus one line here.
    private static readonly IReadOnlyDictionary<SplitType, ISplitStrategy>
        SplitStrategies =
            new Dictionary<SplitType, ISplitStrategy>
            {
                [SplitType.Total] = new TotalSplit(),
                [SplitType.PerPerson] = new PerPersonSplit()
            };

    /// <inheritdoc />
    public async Task<ServiceResult<ExpenseResponse>> Add(long userId,
        long tripId, CreateExpenseRequest request)
    {
        if (request.SplitType is not { } splitType ||
            !SplitStrategies.TryGetValue(splitType, out var strategy))
        {
            return Invalid("This way of splitting is not supported.");
        }

        if (request.Date is not { } date)
        {
            return Invalid("Date is required.");
        }

        // Fails with PERMISSION_DENIED (403) when the caller is not a member of the trip.
        var members = await trips.GetMembers(userId, tripId);
        var memberIds = members.Select(member => member.Id).ToHashSet();

        if (!memberIds.Contains(request.PaidBy))
        {
            return Invalid("The person who paid is not on the trip.");
        }

        if (request.ParticipantIds.Any(participantId =>
                !memberIds.Contains(participantId)))
        {
            return Invalid(
                "An expense can only be split between people on the trip.");
        }

        var shares = strategy.CalculateShares(request);

        // The total is the sum of the shares, so the two can never disagree. For a per person
        // expense this is the amount times the number of people.
        var total = shares.Values.Sum();

        var expense = await expenses.Create(userId, new ExpenseCreation(
            tripId,
            request.Title.Trim(),
            total,
            splitType,
            date,
            request.PaidBy,
            shares));

        return expense.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ExpenseResponse>> GetForTrip(long userId,
        long tripId)
    {
        var tripExpenses = await expenses.GetForTrip(userId, tripId);

        return tripExpenses.Select(expense => expense.ToResponse()).ToList();
    }

    private static ServiceResult<ExpenseResponse> Invalid(string error) =>
        ServiceResult<ExpenseResponse>.Failure(ServiceResult.Invalid(error));

    /// <inheritdoc />
    public async Task<ExpenseResponse> GetById(long userId, long expenseId)
    {
        var expense = await expenses.GetById(userId, expenseId);

        return expense.ToResponse();
    }
    
    /// <inheritdoc />
    public async Task<ServiceResult<ExpenseResponse>> Update(
        long userId, long expenseId, UpdateExpenseRequest request)
    {
        var existingExpense = await expenses.GetById(userId, expenseId);
        if (!CanEdit(existingExpense, userId))
        {
            return ServiceResult<ExpenseResponse>.Failure(
                ServiceResult.Forbidden());
        }

        if (request.SplitType is not { } splitType ||
            !SplitStrategies.TryGetValue(splitType, out var strategy))
        {
            return Invalid("This way of splitting is not supported.");
        }

        if (request.Date is not { } date)
        {
            return Invalid("Date is required.");
        }

        var members = await trips.GetMembers(userId, existingExpense.TripId);
        var memberIds = members.Select(member => member.Id).ToHashSet();

        if (!memberIds.Contains(request.PaidBy))
        {
            return Invalid("The person who paid is not on the trip.");
        }

        if (request.ParticipantIds.Any(participantId => 
                !memberIds.Contains(participantId)))
        {
            return Invalid("An expense can only be split between people on the trip.");
        }
        var shares = strategy.CalculateShares(request);
        var total = shares.Values.Sum();
        var expense = await expenses.Update(userId, new ExpenseUpdate(
            expenseId,
            request.Title.Trim(),
            total,
            splitType,
            date,
            request.PaidBy,
            shares));

        return expense.ToResponse();
    }
    
    /// <inheritdoc />
    public async Task<ServiceResult> Delete(long userId, long expenseId)
    {
        var existingExpense = await expenses.GetById(userId, expenseId);

        if (!CanEdit(existingExpense, userId))
        {
            return ServiceResult.Forbidden();
        }

        await expenses.Delete(userId, expenseId);

        return ServiceResult.Success();
    }

    private static bool CanEdit(TripExpense expense, long userId) => EditRules.CanEditExpense(
        userId, expense.CreatedBy, expense.CreatedByDeleted,
        expense.Shares.Any(share => share.Participant.Id == expense.CreatedBy),
        expense.PaidBy.Id, expense.PaidBy.IsDeleted);
}
