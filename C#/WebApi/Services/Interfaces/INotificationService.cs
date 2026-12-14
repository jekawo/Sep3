using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, int limit);

    Task<UnreadCountResponse> CountUnread(long userId);

    Task MarkRead(long userId, long notificationId);

    Task<long> MarkAllRead(long userId);

    /// <summary>
    /// Stores a notification for each user and tells their open devices. It is a side effect of
    /// something that already succeeded, so a failure here is logged and never reaches the caller.
    /// </summary>
    Task Notify(IEnumerable<long> userIds, string type, string title, string? message = null, long? tripId = null);
}
