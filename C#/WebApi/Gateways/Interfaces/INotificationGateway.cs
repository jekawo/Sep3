using WebApi.Models.Notifications;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to notifications in the data server.</summary>
public interface INotificationGateway
{
    /// <summary>Stores one notification per recipient.</summary>
    Task<IReadOnlyList<Notification>> Create(NotificationCreation creation);

    /// <summary>Newest first. A limit of 0 means the data server's default, a null type means all types.</summary>
    Task<IReadOnlyList<Notification>> GetForUser(long userId, bool unreadOnly, string? type, int limit);

    /// <summary>Counts a user's unread notifications.</summary>
    Task<long> CountUnread(long userId);

    /// <summary>Fails with NOT_FOUND when the notification is not the user's.</summary>
    Task MarkRead(long userId, long notificationId);

    /// <returns>How many were unread.</returns>
    Task<long> MarkAllRead(long userId);

    /// <summary>
    /// Marks the user's unread notifications of the type as read, found by what they refer to.
    /// A reference also covers the other notifications about the same trip.
    /// </summary>
    /// <returns>How many were unread.</returns>
    Task<long> MarkReadMatching(long userId, string type, long? referenceId, long? tripId);
}
