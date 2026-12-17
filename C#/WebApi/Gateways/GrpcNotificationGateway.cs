using Tagalong.Contracts;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Notifications;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Notifications, stored by the data server.</summary>
public class GrpcNotificationGateway(
    Proto.NotificationService.NotificationServiceClient client) : INotificationGateway
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Notification>> Create(NotificationCreation creation)
    {
        var request = new Proto.CreateNotificationsRequest
        {
            Type = creation.Type,
            Title = creation.Title,
            Message = creation.Message ?? string.Empty,
            TripId = creation.TripId ?? 0,
            ActorId = creation.ActorId ?? 0,
            ReferenceId = creation.ReferenceId ?? 0,
            MarkRead = creation.AlreadyRead
        };
        request.UserIds.AddRange(creation.UserIds);

        var response = await client.CreateNotificationsAsync(request);

        return response.Notifications.Select(ToModel).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Notification>> GetForUser(
        long userId, bool unreadOnly, string? type, int limit)
    {
        var response = await client.ListNotificationsAsync(new Proto.ListNotificationsRequest
        {
            UserId = userId,
            UnreadOnly = unreadOnly,
            Type = type ?? string.Empty,
            Limit = limit
        });

        return response.Notifications.Select(ToModel).ToList();
    }

    /// <inheritdoc />
    public async Task<long> CountUnread(long userId) =>
        (await client.CountUnreadAsync(new Proto.CountUnreadRequest { UserId = userId })).Count;

    /// <inheritdoc />
    public async Task MarkRead(long userId, long notificationId) =>
        await client.MarkReadAsync(new Proto.MarkReadRequest { UserId = userId, NotificationId = notificationId });

    /// <inheritdoc />
    public async Task<long> MarkAllRead(long userId) =>
        (await client.MarkAllReadAsync(new Proto.MarkAllReadRequest { UserId = userId })).Updated;

    /// <inheritdoc />
    public async Task<long> MarkReadMatching(long userId, string type, long? referenceId, long? tripId) =>
        (await client.MarkReadMatchingAsync(new Proto.MarkReadMatchingRequest
        {
            UserId = userId,
            Type = type,
            ReferenceId = referenceId ?? 0,
            TripId = tripId ?? 0
        })).Updated;

    private static Notification ToModel(Proto.Notification notification) => new(
        notification.Id,
        notification.UserId,
        notification.Type,
        notification.Title,
        string.IsNullOrEmpty(notification.Message) ? null : notification.Message,
        notification.TripId == 0 ? null : notification.TripId,
        notification.CreatedAt.ToDateTimeOffset(),
        notification.ReadAt?.ToDateTimeOffset(),
        notification.ActorId == 0 ? null : notification.ActorId,
        NullIfEmpty(notification.ActorName),
        NullIfEmpty(notification.TripTitle),
        ParseDate(notification.TripStartDate),
        ParseDate(notification.TripEndDate),
        notification.ReferenceId == 0 ? null : notification.ReferenceId,
        Enum.TryParse<InviteStatus>(notification.InviteStatus, true, out var status) ? status : null);

    private static string? NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

    private static DateOnly? ParseDate(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date) ? date : null;
}
