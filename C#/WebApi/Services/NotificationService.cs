using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Notifications;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Stores notifications and tells the recipients' open clients that they changed.</summary>
public class NotificationService(
    INotificationGateway notifications,
    ITripNotifier notifier,
    ILogger<NotificationService> logger) : INotificationService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<NotificationDto>> GetForUser(
        long userId, bool unreadOnly, string? type, int limit)
    {
        var found = await notifications.GetForUser(
            userId, unreadOnly, string.IsNullOrWhiteSpace(type) ? null : type.Trim(), limit);

        return found.Select(ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<UnreadCountResponse> CountUnread(long userId) =>
        new(await notifications.CountUnread(userId));

    /// <inheritdoc />
    public Task MarkRead(long userId, long notificationId) => notifications.MarkRead(userId, notificationId);

    /// <inheritdoc />
    public Task<long> MarkAllRead(long userId) => notifications.MarkAllRead(userId);

    /// <inheritdoc />
    public async Task Notify(
        IEnumerable<long> userIds, string type, string title, string? message = null, long? tripId = null,
        long? actorId = null, long? referenceId = null, bool alreadyRead = false)
    {
        var recipients = userIds.Distinct().ToList();

        if (recipients.Count == 0)
        {
            return;
        }

        try
        {
            await notifications.Create(new NotificationCreation(
                recipients, type, title, message, tripId, actorId, referenceId, alreadyRead));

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

    /// <inheritdoc />
    public async Task MarkInviteHandled(long userId, long inviteId, long? tripId = null)
    {
        try
        {
            var updated = await notifications.MarkReadMatching(
                userId, NotificationType.InviteReceived, inviteId, tripId);

            if (updated > 0)
            {
                // The user's other devices drop the badge and the buttons.
                await notifier.UserChanged(userId, UserScope.Notifications);
            }
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Could not mark the notification for invite {InviteId} as read.", inviteId);
        }
    }

    private static NotificationDto ToDto(Notification notification) => new(
        notification.Id,
        notification.Type,
        notification.Title,
        notification.Message,
        notification.TripId,
        notification.CreatedAt,
        notification.ReadAt,
        notification.ActorId,
        notification.ActorName,
        notification.TripTitle,
        notification.TripStartDate,
        notification.TripEndDate,
        notification.ReferenceId,
        notification.InviteStatus);
}
