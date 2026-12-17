namespace WebApi.Models.Trips;

// Invite links and direct invites are two separate things, stored separately.

/// <param name="ExpiresAt">UTC.</param>
public record InviteLink(long Id, long TripId, string Token, DateTime ExpiresAt, string WrappedTripKey = "");

/// <param name="Token">The hash of the token.</param>
/// <param name="WrappedTripKey">The trip key, openable only with the token itself.</param>
public record InviteLinkCreation(long TripId, string Token, int ValidDays, string WrappedTripKey);

/// <param name="Recipient">An email or username.</param>
/// <param name="ExpiresAt">UTC.</param>
public record DirectInvite(long Id, long TripId, string Recipient, DateTime ExpiresAt);

/// <summary>The direct invites to create for a trip.</summary>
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
