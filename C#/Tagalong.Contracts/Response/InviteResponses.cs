namespace Tagalong.Contracts.Response;

/// <param name="Token">Anyone holding the token can join the trip until it expires.</param>
/// <param name="ExpiresAt">UTC.</param>
public record InviteLinkResponse(long Id, long TripId, string Token, DateTime ExpiresAt);

/// <param name="InvitedEmailOrUsername">In lower case.</param>
/// <param name="ExpiresAt">UTC.</param>
public record DirectInviteResponse(long Id, long TripId, string InvitedEmailOrUsername, DateTime ExpiresAt);

/// <summary>A direct invite the calling user has not answered yet.</summary>
/// <param name="Id">Used to accept or decline the invite.</param>
/// <param name="InvitedEmailOrUsername">What the invite was addressed to, in lower case.</param>
/// <param name="CreatedAt">UTC.</param>
/// <param name="ExpiresAt">UTC.</param>
public record PendingInviteResponse(
    long Id,
    TripResponse Trip,
    UserSummaryResponse InvitedBy,
    string InvitedEmailOrUsername,
    string Status,
    DateTime CreatedAt,
    DateTime ExpiresAt);
