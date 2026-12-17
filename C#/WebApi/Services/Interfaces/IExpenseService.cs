using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>All operations require the user to be a member of the trip.</summary>
public interface IExpenseService
{
    /// <summary>
    /// Works out the shares and saves the expense. The request must already be validated.
    /// Fails as Invalid when the payer or a participant is not on the trip.
    /// </summary>
    Task<ServiceResult<ExpenseResponse>> Add(long userId, long tripId, CreateExpenseRequest request);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<ExpenseResponse>> GetForTrip(long userId, long tripId);
    
    /// <summary>Returns one expense with its shares.</summary>
    Task<ExpenseResponse> GetById(long userId, long expenseId);

    /// <summary>Changes an expense and recalculates the shares, if the caller may edit it.</summary>
    Task<ServiceResult<ExpenseResponse>> Update(
        long userId, long expenseId, UpdateExpenseRequest request);

    Task<ServiceResult> Delete(long userId, long expenseId);}
