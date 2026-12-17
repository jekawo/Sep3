using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>
/// The data server checks that the user is a member of the trip and only saves what it is given:
/// the shares must already be worked out. A missing trip or a user without access results in an RpcException.
/// </summary>
public interface IExpenseGateway
{
    /// <summary>Stores a new expense with its shares.</summary>
    Task<TripExpense> Create(long userId, ExpenseCreation expense);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<TripExpense>> GetForTrip(long userId, long tripId);
    /// <summary>Returns one expense.</summary>
    Task<TripExpense> GetById(long userId, long expenseId);

    /// <summary>Replaces an expense and its shares.</summary>
    Task<TripExpense> Update(long userId, ExpenseUpdate expense);

    /// <summary>Deletes an expense.</summary>
    Task Delete(long userId, long expenseId);
}
