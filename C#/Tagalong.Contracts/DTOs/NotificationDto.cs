namespace Tagalong.Contracts.DTOs;

/// <summary>A notification. ReadAt is null while it is unread. TripId is null when it is not about a trip.</summary>
public record NotificationDto(
    long Id,
    string Type,
    string Title,
    string Message,
    long? TripId,
    DateTime CreatedAt,
    DateTime? ReadAt);