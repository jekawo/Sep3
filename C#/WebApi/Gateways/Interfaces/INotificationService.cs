using Tagalong.Contracts.DTOs;

namespace WebApi.Services.Interfaces;

public interface INotificationService
{
    Task NotifyTripMembers(long actorId, long tripId, string type, string title, string message);

    Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, int limit);

    Task<long> CountUnread(long userId);

    Task MarkRead(long userId, long notificationId);

    Task MarkAllRead(long userId);
}