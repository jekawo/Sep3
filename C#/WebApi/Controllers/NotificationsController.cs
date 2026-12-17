using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

/// <summary>The caller's in-app notifications.</summary>
[Route("api/[controller]")]
[Authorize]
[ApiController]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    // 0 lets the data server choose.
    private const int MaxLimit = 200;

    // type narrows the list to one kind, for example InviteReceived for the Invites filter.
    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool unreadOnly = false, [FromQuery] string? type = null, [FromQuery] int limit = 0)
    {
        if (limit is < 0 or > MaxLimit)
        {
            return UnprocessableEntity($"Limit must be between 0 and {MaxLimit}.");
        }

        return Ok(await notificationService.GetForUser(User.GetUserId(), unreadOnly, type, limit));
    }

    /// <summary>Returns how many notifications are unread.</summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        return Ok(await notificationService.CountUnread(User.GetUserId()));
    }

    // 404 when the notification is not the caller's, so ids of other users' notifications are not revealed.
    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id)
    {
        await notificationService.MarkRead(User.GetUserId(), id);

        return NoContent();
    }

    /// <summary>Marks all the caller's notifications as read.</summary>
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await notificationService.MarkAllRead(User.GetUserId());

        return NoContent();
    }
}
