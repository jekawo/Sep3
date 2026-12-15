using Tagalong.Contracts.Request;

namespace Tagalong.Contracts.Response;

/// <param name="Amount">Always the total. The shares add up to exactly this amount.</param>
/// <param name="Edited">True if the expense was changed after it was added.</param>
public record ExpenseResponse(
    long Id,
    long TripId,
    string Title,
    decimal Amount,
    SplitType SplitType,
    DateOnly Date,
    UserSummaryResponse PaidBy,
    long  CreatedBy,
    bool Edited,
    IReadOnlyList<ExpenseShareResponse> Shares,
    bool CreatedByDeleted = false);

/// <param name="Share">What this person owes for the expense.</param>
public record ExpenseShareResponse(UserSummaryResponse Participant, decimal Share);
