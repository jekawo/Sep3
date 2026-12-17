using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>In-app notifications.</summary>
public interface INotificationService
{
    /// <summary>Lists the user's notifications, optionally only unread ones or one type.</summary>
    /// <param name="type">Only this type, such as <c>InviteReceived</c>. Null means all.</param>
    Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, string? type, int limit);

    /// <summary>Counts the user's unread notifications.</summary>
    Task<UnreadCountResponse> CountUnread(long userId);

    /// <summary>Marks one of the user's notifications as read.</summary>
    Task MarkRead(long userId, long notificationId);

    /// <summary>Marks all of them as read and returns how many there were.</summary>
    Task<long> MarkAllRead(long userId);

    /// <summary>Sends the same notification to several users.</summary>
    /// <summary>
    /// Stores a notification for each user and tells their open devices. It is a side effect of
    /// something that already succeeded, so a failure here is logged and never reaches the caller.
    /// </summary>
    /// <param name="actorId">The person who caused it, shown by name.</param>
    /// <param name="referenceId">
    /// What it is about, such as an invite's id. Notifying again with the same reference replaces the
    /// earlier notification, so it moves to the top as unread.
    /// </param>
    /// <param name="alreadyRead">For what the user did themselves: stored as read, so it does not count as unread.</param>
    Task Notify(IEnumerable<long> userIds, string type, string title, string? message = null, long? tripId = null,
        long? actorId = null, long? referenceId = null, bool alreadyRead = false);

    /// <summary>
    /// The user accepted or declined an invite, so its notification no longer needs attention: it is marked
    /// as read, on all their devices. Like <see cref="Notify"/>, a failure is logged and not thrown.
    /// </summary>
    Task MarkInviteHandled(long userId, long inviteId, long? tripId = null);
}
