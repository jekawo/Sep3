using WebApi.Models.Notifications;

namespace WebApi.Gateways.Interfaces;

public interface INotificationGateway
{
    Task<IReadOnlyList<Notification>> Create(NotificationCreation creation);

    /// <summary>Newest first. A limit of 0 means the data server's default.</summary>
    Task<IReadOnlyList<Notification>> GetForUser(long userId, bool unreadOnly, int limit);

    Task<long> CountUnread(long userId);

    /// <summary>Fails with NOT_FOUND when the notification is not the user's.</summary>
    Task MarkRead(long userId, long notificationId);

    /// <returns>How many were unread.</returns>
    Task<long> MarkAllRead(long userId);
}
