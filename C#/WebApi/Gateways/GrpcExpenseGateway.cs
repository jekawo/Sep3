using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Expenses and their shares, stored by the data server.</summary>
public class GrpcExpenseGateway(
    Proto.ExpenseService.ExpenseServiceClient client) : IExpenseGateway
{
    public async Task<TripExpense>
        Create(long userId, ExpenseCreation expense) =>
        (await client.CreateExpenseAsync(expense.ToProto(userId))).ToModel();

    /// <inheritdoc />
    public async Task<IReadOnlyList<TripExpense>> GetForTrip(long userId,
        long tripId)
    {
        var response = await client.ListExpensesAsync(
            new Proto.ListExpensesRequest
                { RequestingUserId = userId, TripId = tripId });

        return response.Expenses.Select(expense => expense.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<TripExpense> GetById(long userId, long expenseId)
    {
        var request = new Proto.GetExpenseRequest
        {
            RequestingUserId = userId,
            ExpenseId = expenseId
        };
        var response = await client.GetExpenseAsync(request);
        return response.ToModel();
    }

    /// <inheritdoc />
    public async Task<TripExpense> Update(long userId, ExpenseUpdate expense)
    {
        var request = expense.ToProto(userId);
        var response = await client.UpdateExpenseAsync(request);
        return response.ToModel();
    }
    
    /// <inheritdoc />
    public async Task Delete(long userId, long expenseId)
    {
        var request = new Proto.DeleteExpenseRequest
        {
            RequestingUserId = userId,
            ExpenseId = expenseId
        };

        await client.DeleteExpenseAsync(request);
    }
}