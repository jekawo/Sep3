namespace WebApi.Models.Notifications;

public record Notification(
    long Id,
    long UserId,
    string Type,
    string Title,
    string? Message,
    long? TripId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);

/// <summary>One notification, sent to every user in <see cref="UserIds"/>.</summary>
public record NotificationCreation(
    IReadOnlyList<long> UserIds,
    string Type,
    string Title,
    string? Message,
    long? TripId);
