using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Route("api/notifications")]
[Authorize]
[ApiController]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool unreadOnly = false, [FromQuery] int limit = 0)
    {
        return Ok(await notificationService.GetForUser(User.GetUserId(), unreadOnly, limit));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        return Ok(await notificationService.CountUnread(User.GetUserId()));
    }

    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id)
    {
        await notificationService.MarkRead(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await notificationService.MarkAllRead(User.GetUserId());
        return NoContent();
    }
}