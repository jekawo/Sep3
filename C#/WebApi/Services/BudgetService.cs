using Tagalong.Contracts.DTOs;
using Tagalong.Grpc;
using WebApi.Gateways.Interfaces;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Maps the data server's personal budget summary to the client's format.</summary>
public class BudgetService(IBudgetGateway budgetGateway) : IBudgetService
{
    /// <inheritdoc />
    public async Task<BudgetSummaryDto> GetBudgetSummaryAsync(long tripId, long userId)
    {
        var grpcResult = await budgetGateway.GetPersonalBudgetSummary(userId, tripId);

        var result = new BudgetSummaryDto()
        {
            // "Has..." tells "no budget" apart from a budget of 0.
            Budget = grpcResult.HasTripBudget ? grpcResult.TripBudget : null,
            Activities = grpcResult.RegisteredActivityExpenses.Select(MapToActivityExpenseDto).ToList(),
            Spent = grpcResult.ExpenseShare
        };
        return result;
    }

    private static ActivityExpenseDto MapToActivityExpenseDto(ActivityExpense activityExpense)
    {
        return new ActivityExpenseDto()
        {
            Title = activityExpense.Title,
            Price = activityExpense.Price
        };
    }
}
