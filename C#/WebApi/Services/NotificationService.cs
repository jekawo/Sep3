using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using WebApi.Gateways.Interfaces;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

public class NotificationService(
    INotificationGateway gateway,
    IHubContext<LiveHub, IHubCallbacks> hubContext,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task NotifyTripMembers(
        long actorId, long tripId, string type, string title, string message)
    {
        try
        {
            var members = await gateway.GetTripMemberIds(actorId, tripId);
            var recipients = members.Where(id => id != actorId).ToList();

            if (recipients.Count == 0)
            {
                return;
            }

            var created = await gateway.Create(recipients, type, title, message, tripId);

            foreach (var (userId, notification) in recipients.Zip(created))
            {
                await hubContext.Clients.User(userId.ToString()).ReceiveNotification(notification);
            }
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Could not create notifications for trip {TripId}", tripId);
        }
    }

    public Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, int limit) =>
        gateway.GetForUser(userId, unreadOnly, limit);

    public Task<long> CountUnread(long userId) => gateway.CountUnread(userId);

    public Task MarkRead(long userId, long notificationId) => gateway.MarkRead(userId, notificationId);

    public Task MarkAllRead(long userId) => gateway.MarkAllRead(userId);
}