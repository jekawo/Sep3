namespace Tagalong.Contracts.DTOs;

/// <param name="Type">What happened, as a code such as <c>InviteReceived</c>, for choosing an icon or a link.</param>
/// <param name="TripId">The trip it is about, if any.</param>
/// <param name="ReadAt">Null while the notification is unread.</param>
public record NotificationDto(
    long Id,
    string Type,
    string Title,
    string? Message,
    long? TripId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
