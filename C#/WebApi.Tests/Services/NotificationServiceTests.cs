using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Tagalong.Contracts;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Notifications;
using WebApi.Services;

namespace WebApi.Tests.Services;

public class NotificationServiceTests
{
    private sealed class FakeGateway : INotificationGateway
    {
        public List<NotificationCreation> Created { get; } = [];
        public List<Notification> Stored { get; set; } = [];
        public Exception? CreateError { get; set; }
        public (long UserId, bool UnreadOnly, int Limit)? Listed { get; private set; }
        public (long UserId, long Id)? Marked { get; private set; }

        public Task<IReadOnlyList<Notification>> Create(NotificationCreation creation)
        {
            if (CreateError is not null)
            {
                return Task.FromException<IReadOnlyList<Notification>>(CreateError);
            }

            Created.Add(creation);

            return Task.FromResult<IReadOnlyList<Notification>>([]);
        }

        public Task<IReadOnlyList<Notification>> GetForUser(long userId, bool unreadOnly, int limit)
        {
            Listed = (userId, unreadOnly, limit);

            return Task.FromResult<IReadOnlyList<Notification>>(Stored);
        }

        public Task<long> CountUnread(long userId) => Task.FromResult(3L);

        public Task MarkRead(long userId, long notificationId)
        {
            Marked = (userId, notificationId);

            return Task.CompletedTask;
        }

        public Task<long> MarkAllRead(long userId) => Task.FromResult(2L);
    }

    private sealed class FakeNotifier : ITripNotifier
    {
        public List<(long UserId, UserScope Scope)> UserChanges { get; } = [];

        public Task Changed(long tripId, LiveScope scope) => Task.CompletedTask;

        public Task Boot(long tripId, long userId) => Task.CompletedTask;

        public Task UserChanged(long userId, UserScope scope)
        {
            UserChanges.Add((userId, scope));

            return Task.CompletedTask;
        }

        public Task Disconnect(long userId) => Task.CompletedTask;
    }

    private static (NotificationService Service, FakeGateway Gateway, FakeNotifier Notifier) Create()
    {
        var gateway = new FakeGateway();
        var notifier = new FakeNotifier();

        return (new NotificationService(gateway, notifier, NullLogger<NotificationService>.Instance), gateway, notifier);
    }

    [Fact]
    public async Task Notify_StoresOnceForEachDistinctUser_AndTellsTheirDevices()
    {
        var (service, gateway, notifier) = Create();

        await service.Notify([5, 6, 5], NotificationType.ExpenseAdded, "Title", "Message", 9);

        var created = Assert.Single(gateway.Created);
        Assert.Equal([5L, 6L], created.UserIds);
        Assert.Equal(NotificationType.ExpenseAdded, created.Type);
        Assert.Equal("Message", created.Message);
        Assert.Equal(9L, created.TripId);
        Assert.Equal(
            [(5L, UserScope.Notifications), (6L, UserScope.Notifications)],
            notifier.UserChanges);
    }

    [Fact]
    public async Task Notify_WithNoRecipients_DoesNothing()
    {
        var (service, gateway, notifier) = Create();

        await service.Notify([], NotificationType.InviteReceived, "Title");

        Assert.Empty(gateway.Created);
        Assert.Empty(notifier.UserChanges);
    }

    [Fact]
    public async Task Notify_WhenStoringFails_DoesNotThrow_AndTellsNobody()
    {
        var (service, gateway, notifier) = Create();
        gateway.CreateError = new RpcException(new Status(StatusCode.Unavailable, "down"));

        await service.Notify([5], NotificationType.InviteReceived, "Title");

        Assert.Empty(notifier.UserChanges);
    }

    [Fact]
    public async Task GetForUser_PassesTheFiltersOn_AndMapsToDtos()
    {
        var (service, gateway, _) = Create();
        var now = DateTimeOffset.UtcNow;
        gateway.Stored = [new Notification(1, 5, "T", "Title", null, null, now, null)];

        var result = await service.GetForUser(5, true, 20);

        Assert.Equal((5L, true, 20), gateway.Listed);
        var dto = Assert.Single(result);
        Assert.Equal(1L, dto.Id);
        Assert.Equal("Title", dto.Title);
        Assert.Null(dto.ReadAt);
        Assert.Equal(now, dto.CreatedAt);
    }

    [Fact]
    public async Task CountUnread_ReturnsTheCount()
    {
        var (service, _, _) = Create();

        Assert.Equal(3L, (await service.CountUnread(5)).Count);
    }

    [Fact]
    public async Task MarkRead_ForwardsTheUserAndId()
    {
        var (service, gateway, _) = Create();

        await service.MarkRead(5, 77);

        Assert.Equal((5L, 77L), gateway.Marked);
    }
}
