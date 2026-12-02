namespace Tagalong.Contracts.Response;

/// <param name="VoteCount">The number of upvotes.</param>
/// <param name="HasCurrentUserVoted">True if the calling user has upvoted.</param>
/// <param name="Voters">The users who have upvoted.</param>
public record ActivityResponse(
    long Id,
    long TripId,
    string Title,
    string? Description,
    string? Link,
    DateOnly? Date,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Location,
    decimal? PricePerPerson,
    string? Category,
    UserSummaryResponse SuggestedBy,
    int VoteCount,
    bool HasCurrentUserVoted,
    IReadOnlyList<UserSummaryResponse> Voters);
