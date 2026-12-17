using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;
using WebApi.Controllers;
using WebApi.Services.Interfaces;

namespace WebApi.Tests.Controllers;

/// <summary>Tests for NotificationsController.</summary>
public class NotificationsControllerTests
{
    private sealed class FakeService : INotificationService
    {
        public (long UserId, bool UnreadOnly, string? Type, int Limit)? Listed { get; private set; }
        public (long UserId, long Id)? Marked { get; private set; }
        public long? MarkedAllFor { get; private set; }

        public Task<IReadOnlyList<NotificationDto>> GetForUser(
            long userId, bool unreadOnly, string? type, int limit)
        {
            Listed = (userId, unreadOnly, type, limit);

            return Task.FromResult<IReadOnlyList<NotificationDto>>([]);
        }

        public Task<UnreadCountResponse> CountUnread(long userId) => Task.FromResult(new UnreadCountResponse(4));

        public Task MarkRead(long userId, long notificationId)
        {
            Marked = (userId, notificationId);

            return Task.CompletedTask;
        }

        public Task<long> MarkAllRead(long userId)
        {
            MarkedAllFor = userId;

            return Task.FromResult(1L);
        }

        public Task Notify(IEnumerable<long> userIds, string type, string title, string? message = null,
            long? tripId = null, long? actorId = null, long? referenceId = null, bool alreadyRead = false) => Task.CompletedTask;

        public Task MarkInviteHandled(long userId, long inviteId, long? tripId = null) => Task.CompletedTask;
    }

    private static NotificationsController Create(FakeService service) => new(service)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "2")], "TestAuthentication"))
            }
        }
    };

    [Fact]
    public void Controller_RequiresAuthorization() =>
        Assert.True(Attribute.IsDefined(typeof(NotificationsController), typeof(AuthorizeAttribute)));

    [Fact]
    public async Task GetNotifications_UsesTheCallersId()
    {
        var service = new FakeService();

        var result = await Create(service).GetNotifications(true, "InviteReceived", 10);

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal((2L, true, "InviteReceived", 10), service.Listed);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(201)]
    public async Task GetNotifications_RejectsAnOutOfRangeLimit(int limit)
    {
        var service = new FakeService();

        var result = await Create(service).GetNotifications(false, null, limit);

        Assert.IsType<UnprocessableEntityObjectResult>(result);
        Assert.Null(service.Listed);
    }

    [Fact]
    public async Task GetUnreadCount_ReturnsTheCount()
    {
        var result = await Create(new FakeService()).GetUnreadCount();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(4L, Assert.IsType<UnreadCountResponse>(ok.Value).Count);
    }

    [Fact]
    public async Task MarkRead_MarksForTheCaller_AndReturnsNoContent()
    {
        var service = new FakeService();

        var result = await Create(service).MarkRead(9);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal((2L, 9L), service.Marked);
    }

    [Fact]
    public async Task MarkAllRead_MarksForTheCaller()
    {
        var service = new FakeService();

        var result = await Create(service).MarkAllRead();

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(2L, service.MarkedAllFor);
    }
}
