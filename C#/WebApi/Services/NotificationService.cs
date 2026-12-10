using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Notifications;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

public class NotificationService(
    INotificationGateway notifications,
    ITripNotifier notifier,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, int limit)
    {
        var found = await notifications.GetForUser(userId, unreadOnly, limit);

        return found.Select(ToDto).ToList();
    }

    public async Task<UnreadCountResponse> CountUnread(long userId) =>
        new(await notifications.CountUnread(userId));

    public Task MarkRead(long userId, long notificationId) => notifications.MarkRead(userId, notificationId);

    public Task<long> MarkAllRead(long userId) => notifications.MarkAllRead(userId);

    public async Task Notify(
        IEnumerable<long> userIds, string type, string title, string? message = null, long? tripId = null)
    {
        var recipients = userIds.Distinct().ToList();

        if (recipients.Count == 0)
        {
            return;
        }

        try
        {
            await notifications.Create(new NotificationCreation(recipients, type, title, message, tripId));

            foreach (var recipient in recipients)
            {
                await notifier.UserChanged(recipient, UserScope.Notifications);
            }
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Could not create {Type} notifications for {Count} users.", type, recipients.Count);
        }
    }

    private static NotificationDto ToDto(Notification notification) => new(
        notification.Id,
        notification.Type,
        notification.Title,
        notification.Message,
        notification.TripId,
        notification.CreatedAt,
        notification.ReadAt);
}
