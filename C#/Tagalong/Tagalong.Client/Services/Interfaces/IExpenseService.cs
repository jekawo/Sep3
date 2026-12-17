using Tagalong.Contracts.Request; 
using Tagalong.Contracts.Response;
namespace Tagalong.Client.Services.Interfaces;

/// <summary>Calls the WebApi's expense endpoints for a trip. The logged-in user must be a member of the trip.</summary>
public interface IExpenseService
{
    /// <summary>
    /// Adds an expense to the trip. The WebApi works out each person's share,
    /// so the request only says who the expense is split between.
    /// </summary>
    Task<ExpenseResponse> CreateExpenseAsync(int tripId, CreateExpenseRequest request);

    /// <summary>All expenses of the trip, newest first.</summary>
    Task<List<ExpenseResponse>> GetExpensesAsync(int tripId);
    
    /// <summary>Returns one expense of a trip.</summary>
    Task<ExpenseResponse> GetExpenseByIdAsync(int tripId, long expenseId);

    Task<ExpenseResponse> UpdateExpenseAsync(
        int tripId, long expenseId, UpdateExpenseRequest request);

    /// <summary>Deletes an expense.</summary>
    Task DeleteExpenseAsync(int tripId, long expenseId);
}