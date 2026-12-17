using Tagalong.Contracts.Request;

namespace WebApi.Models.Trips;

// Named TripExpense to avoid clashing with the generated gRPC Expense.
/// <param name="Amount">Always the total. The shares add up to exactly this amount.</param>
public record TripExpense(
    long Id,
    long TripId,
    string Title,
    decimal Amount,
    SplitType SplitType,
    DateOnly Date,
    Participant PaidBy,
    long CreatedBy,
    bool Edited,
    IReadOnlyList<ExpenseShare> Shares,
    bool CreatedByDeleted = false);

/// <summary>What one participant owes of an expense.</summary>
public record ExpenseShare(Participant Participant, decimal Share);

/// <summary>A new expense with its shares already worked out.</summary>
/// <param name="Amount">The total, equal to the sum of <paramref name="Shares"/>.</param>
/// <param name="Shares">User id → what that person owes.</param>
public record ExpenseCreation(
    long TripId,
    string Title,
    decimal Amount,
    SplitType SplitType,
    DateOnly Date,
    long PaidBy,
    IReadOnlyDictionary<long, decimal> Shares);

/// <summary>The new values of an existing expense.</summary>
public record ExpenseUpdate(
    long ExpenseId,
    string Title,
    decimal Amount,
    SplitType SplitType,
    DateOnly Date,
    long PaidBy,
    IReadOnlyDictionary<long, decimal> Shares);