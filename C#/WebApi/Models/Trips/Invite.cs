namespace WebApi.Models.Trips;

// Invite links and direct invites are two separate things, stored separately.

/// <param name="ExpiresAt">UTC.</param>
public record InviteLink(long Id, long TripId, string Token, DateTime ExpiresAt);

public record InviteLinkCreation(long TripId, string Token, int ValidDays);

/// <param name="Recipient">An email or username.</param>
/// <param name="ExpiresAt">UTC.</param>
public record DirectInvite(long Id, long TripId, string Recipient, DateTime ExpiresAt);

public record DirectInviteCreation(long TripId, IReadOnlyList<string> Recipients, int ValidDays);

/// <param name="Recipient">The email or username the invite was addressed to.</param>
/// <param name="CreatedAt">UTC.</param>
/// <param name="ExpiresAt">UTC.</param>
public record PendingInvite(
    long Id,
    Trip Trip,
    Participant InvitedBy,
    string Recipient,
    DateTime CreatedAt,
    DateTime ExpiresAt);
