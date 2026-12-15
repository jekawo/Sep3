namespace Tagalong.Contracts.DTOs;

/// <param name="Type">What happened, as a code such as <c>InviteReceived</c>, for choosing an icon or a link.</param>
/// <param name="TripId">The trip it is about, if any.</param>
/// <param name="ReadAt">Null while the notification is unread.</param>
/// <param name="Title">A plain text version, for clients that do not build the sentence themselves.</param>
/// <param name="ActorName">Who caused it, for example the person who sent an invite.</param>
/// <param name="TripTitle">The trip's current title. Dates are the trip's current dates.</param>
/// <param name="InviteId">For <c>InviteReceived</c>: the invite to accept or decline.</param>
/// <param name="InviteStatus">
/// For <c>InviteReceived</c>: show Accept and Decline only while it is <see cref="Tagalong.Contracts.InviteStatus.Pending"/>.
/// </param>
public record NotificationDto(
    long Id,
    string Type,
    string Title,
    string? Message,
    long? TripId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt,
    long? ActorId = null,
    string? ActorName = null,
    string? TripTitle = null,
    DateOnly? TripStartDate = null,
    DateOnly? TripEndDate = null,
    long? InviteId = null,
    InviteStatus? InviteStatus = null);
