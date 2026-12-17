using Tagalong.Contracts;

namespace WebApi.Models.Notifications;

/// <summary>One notification for one user.</summary>
public record Notification(
    long Id,
    long UserId,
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
    long? ReferenceId = null,
    InviteStatus? InviteStatus = null);

/// <summary>
/// One notification, sent to every user in <see cref="UserIds"/>. A notification with the same type
/// and <see cref="ReferenceId"/> that a user already has is replaced.
/// </summary>
public record NotificationCreation(
    IReadOnlyList<long> UserIds,
    string Type,
    string Title,
    string? Message,
    long? TripId,
    long? ActorId = null,
    long? ReferenceId = null,
    bool AlreadyRead = false);
