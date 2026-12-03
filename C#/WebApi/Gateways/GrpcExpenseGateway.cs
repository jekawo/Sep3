using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcExpenseGateway(Proto.ExpenseService.ExpenseServiceClient client) : IExpenseGateway
{
    public async Task<TripExpense> Create(long userId, ExpenseCreation expense) =>
        (await client.CreateExpenseAsync(expense.ToProto(userId))).ToModel();

    public async Task<IReadOnlyList<TripExpense>> GetForTrip(long userId, long tripId)
    {
        var response = await client.ListExpensesAsync(
            new Proto.ListExpensesRequest { RequestingUserId = userId, TripId = tripId });

        return response.Expenses.Select(expense => expense.ToModel()).ToList();
    }
}
