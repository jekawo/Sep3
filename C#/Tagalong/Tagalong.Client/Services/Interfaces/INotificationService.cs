using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services.Interfaces;

public interface INotificationService
{
    Task<List<NotificationDto>> GetNotificationsAsync(bool unreadOnly = false);

    Task<long> GetUnreadCountAsync();

    Task MarkReadAsync(long notificationId);

    Task MarkAllReadAsync();
}