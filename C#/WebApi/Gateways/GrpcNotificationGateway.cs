using WebApi.Gateways.Interfaces;
using WebApi.Models.Notifications;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcNotificationGateway(
    Proto.NotificationService.NotificationServiceClient client) : INotificationGateway
{
    public async Task<IReadOnlyList<Notification>> Create(NotificationCreation creation)
    {
        var request = new Proto.CreateNotificationsRequest
        {
            Type = creation.Type,
            Title = creation.Title,
            Message = creation.Message ?? string.Empty,
            TripId = creation.TripId ?? 0
        };
        request.UserIds.AddRange(creation.UserIds);

        var response = await client.CreateNotificationsAsync(request);

        return response.Notifications.Select(ToModel).ToList();
    }

    public async Task<IReadOnlyList<Notification>> GetForUser(long userId, bool unreadOnly, int limit)
    {
        var response = await client.ListNotificationsAsync(new Proto.ListNotificationsRequest
        {
            UserId = userId,
            UnreadOnly = unreadOnly,
            Limit = limit
        });

        return response.Notifications.Select(ToModel).ToList();
    }

    public async Task<long> CountUnread(long userId) =>
        (await client.CountUnreadAsync(new Proto.CountUnreadRequest { UserId = userId })).Count;

    public async Task MarkRead(long userId, long notificationId) =>
        await client.MarkReadAsync(new Proto.MarkReadRequest { UserId = userId, NotificationId = notificationId });

    public async Task<long> MarkAllRead(long userId) =>
        (await client.MarkAllReadAsync(new Proto.MarkAllReadRequest { UserId = userId })).Updated;

    private static Notification ToModel(Proto.Notification notification) => new(
        notification.Id,
        notification.UserId,
        notification.Type,
        notification.Title,
        string.IsNullOrEmpty(notification.Message) ? null : notification.Message,
        notification.TripId == 0 ? null : notification.TripId,
        notification.CreatedAt.ToDateTimeOffset(),
        notification.ReadAt?.ToDateTimeOffset());
}
