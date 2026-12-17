using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Tagalong.Contracts;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Notifications;
using WebApi.Services;

namespace WebApi.Tests.Services;

/// <summary>Tests for NotificationService.</summary>
public class NotificationServiceTests
{
    private sealed class FakeGateway : INotificationGateway
    {
        public List<NotificationCreation> Created { get; } = [];
        public List<Notification> Stored { get; set; } = [];
        public Exception? CreateError { get; set; }
        public (long UserId, bool UnreadOnly, string? Type, int Limit)? Listed { get; private set; }
        public (long UserId, long Id)? Marked { get; private set; }
        public (long UserId, string Type, long? ReferenceId, long? TripId)? MarkedMatching { get; private set; }
        public Exception? MatchingError { get; set; }
        public long MatchingUpdated { get; set; } = 1;

        public Task<IReadOnlyList<Notification>> Create(NotificationCreation creation)
        {
            if (CreateError is not null)
            {
                return Task.FromException<IReadOnlyList<Notification>>(CreateError);
            }

            Created.Add(creation);

            return Task.FromResult<IReadOnlyList<Notification>>([]);
        }

        public Task<IReadOnlyList<Notification>> GetForUser(
            long userId, bool unreadOnly, string? type, int limit)
        {
            Listed = (userId, unreadOnly, type, limit);

            return Task.FromResult<IReadOnlyList<Notification>>(Stored);
        }

        public Task<long> CountUnread(long userId) => Task.FromResult(3L);

        public Task MarkRead(long userId, long notificationId)
        {
            Marked = (userId, notificationId);

            return Task.CompletedTask;
        }

        public Task<long> MarkAllRead(long userId) => Task.FromResult(2L);

        public Task<long> MarkReadMatching(long userId, string type, long? referenceId, long? tripId)
        {
            if (MatchingError is not null)
            {
                return Task.FromException<long>(MatchingError);
            }

            MarkedMatching = (userId, type, referenceId, tripId);

            return Task.FromResult(MatchingUpdated);
        }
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

        var result = await service.GetForUser(5, true, " InviteReceived ", 20);

        Assert.Equal((5L, true, "InviteReceived", 20), gateway.Listed);
        var dto = Assert.Single(result);
        Assert.Equal(1L, dto.Id);
        Assert.Equal("Title", dto.Title);
        Assert.Null(dto.ReadAt);
        Assert.Equal(now, dto.CreatedAt);
    }

    [Fact]
    public async Task GetForUser_WithABlankType_AsksForAllTypes()
    {
        var (service, gateway, _) = Create();

        await service.GetForUser(5, false, "  ", 0);

        Assert.Null(gateway.Listed!.Value.Type);
    }

    [Fact]
    public async Task GetForUser_MapsTheInviteDetails()
    {
        var (service, gateway, _) = Create();
        gateway.Stored =
        [
            new Notification(1, 5, NotificationType.InviteReceived, "Title", null, 9, DateTimeOffset.UtcNow, null,
                ActorId: 3, ActorName: "Hatice", TripTitle: "Copenhagen weekend",
                TripStartDate: new DateOnly(2027, 1, 16), TripEndDate: new DateOnly(2027, 1, 17),
                ReferenceId: 42, InviteStatus: InviteStatus.Pending)
        ];

        var dto = Assert.Single(await service.GetForUser(5, false, null, 0));

        Assert.Equal(3L, dto.ActorId);
        Assert.Equal("Hatice", dto.ActorName);
        Assert.Equal("Copenhagen weekend", dto.TripTitle);
        Assert.Equal(new DateOnly(2027, 1, 16), dto.TripStartDate);
        Assert.Equal(new DateOnly(2027, 1, 17), dto.TripEndDate);
        Assert.Equal(42L, dto.InviteId);
        Assert.Equal(InviteStatus.Pending, dto.InviteStatus);
    }

    [Fact]
    public async Task Notify_PassesTheActorAndReferenceOn()
    {
        var (service, gateway, _) = Create();

        await service.Notify([5], NotificationType.InviteReceived, "Title", tripId: 9, actorId: 3, referenceId: 42);

        var created = Assert.Single(gateway.Created);
        Assert.Equal(3L, created.ActorId);
        Assert.Equal(42L, created.ReferenceId);
    }

    [Fact]
    public async Task Notify_CanStoreTheNotificationAsRead()
    {
        var (service, gateway, _) = Create();

        await service.Notify([5], NotificationType.TripJoined, "Title", tripId: 9, alreadyRead: true);

        Assert.True(Assert.Single(gateway.Created).AlreadyRead);
    }

    [Fact]
    public async Task MarkInviteHandled_MarksTheInvitesNotification_AndTellsTheUsersDevices()
    {
        var (service, gateway, notifier) = Create();

        await service.MarkInviteHandled(5, 42, 9);

        Assert.Equal((5L, NotificationType.InviteReceived, (long?)42, (long?)9), gateway.MarkedMatching);
        Assert.Equal([(5L, UserScope.Notifications)], notifier.UserChanges);
    }

    [Fact]
    public async Task MarkInviteHandled_WhenNothingWasUnread_TellsNobody()
    {
        var (service, gateway, notifier) = Create();
        gateway.MatchingUpdated = 0;

        await service.MarkInviteHandled(5, 42);

        Assert.Empty(notifier.UserChanges);
    }

    [Fact]
    public async Task MarkInviteHandled_WhenTheDataServerFails_DoesNotThrow()
    {
        var (service, gateway, _) = Create();
        gateway.MatchingError = new RpcException(new Status(StatusCode.Unavailable, "down"));

        await service.MarkInviteHandled(5, 42);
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
