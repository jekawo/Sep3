using Tagalong.Contracts.DTOs;

namespace WebApi.Gateways.Interfaces;

public interface INotificationGateway
{
    Task<IReadOnlyList<NotificationDto>> Create(
        IReadOnlyList<long> userIds, string type, string title, string message, long tripId);

    Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, int limit);

    Task<long> CountUnread(long userId);

    Task MarkRead(long userId, long notificationId);

    Task<long> MarkAllRead(long userId);

    Task<IReadOnlyList<long>> GetTripMemberIds(long actorId, long tripId);
}