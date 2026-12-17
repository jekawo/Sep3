using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>The user's notifications.</summary>
public interface INotificationService
{
    /// <summary>The user's notifications, newest first.</summary>
    Task<List<NotificationDto>> GetNotificationsAsync(bool unreadOnly = false);

    /// <summary>How many are unread.</summary>
    Task<long> GetUnreadCountAsync();

    /// <summary>Marks one as read.</summary>
    Task MarkReadAsync(long notificationId);

    /// <summary>Marks all as read.</summary>
    Task MarkAllReadAsync();
}
