using Tagalong.Contracts;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Models.User;
using WebApi.Services;
using WebApi.Services.Interfaces;

namespace WebApi.Tests.Services;

// What InviteService tells the notifications about direct invites.
public class InviteNotificationTests
{
    private sealed class FakeInvites : IInviteGateway
    {
        public List<DirectInvite> Created { get; set; } = [];
        public Trip? Joined { get; set; }
        public List<(string Action, long InviteId)> Answered { get; } = [];
        public Exception? AnswerError { get; set; }

        public Task<InviteLink> CreateLink(long userId, InviteLinkCreation link) => throw new NotSupportedException();

        public Task<InviteLink> GetLink(string tokenHash) =>
            Task.FromResult(new InviteLink(1, Joined?.Id ?? 0, tokenHash, DateTime.UtcNow.AddDays(1), "wrapped"));

        public Task<Trip> AcceptLink(long userId, string tokenHash, string wrappedTripKey) => Task.FromResult(Joined!);

        public Task<IReadOnlyList<DirectInvite>> CreateDirect(long userId, DirectInviteCreation invites) =>
            Task.FromResult<IReadOnlyList<DirectInvite>>(Created);

        public Task<IReadOnlyList<PendingInvite>> GetPending(long userId) => throw new NotSupportedException();

        public Task<Trip> AcceptDirect(long userId, long inviteId)
        {
            if (AnswerError is not null)
            {
                return Task.FromException<Trip>(AnswerError);
            }

            Answered.Add(("accept", inviteId));

            return Task.FromResult(Joined!);
        }

        public Task DeclineDirect(long userId, long inviteId)
        {
            if (AnswerError is not null)
            {
                return Task.FromException(AnswerError);
            }

            Answered.Add(("decline", inviteId));

            return Task.CompletedTask;
        }
    }

    private sealed class FakeUsers(Dictionary<string, long> byLogin) : IUserGateway
    {
        public Task<User?> GetById(long id) => throw new NotSupportedException();

        public Task<User?> GetByLogin(string usernameOrEmail) =>
            Task.FromResult<User?>(byLogin.TryGetValue(usernameOrEmail, out var id)
                ? new User { Id = id, Username = usernameOrEmail, Email = "", PasswordHash = "", Salt = "" }
                : null);

        public Task Create(UserCreation user) => throw new NotSupportedException();

        public Task<bool> Update(UserUpdate update) => throw new NotSupportedException();

        public Task<UserDeletion?> Delete(long id) => throw new NotSupportedException();
    }

    private sealed class FakeNotifier : ITripNotifier
    {
        public Task Changed(long tripId, LiveScope scope) => Task.CompletedTask;

        public Task Boot(long tripId, long userId) => Task.CompletedTask;

        public Task UserChanged(long userId, UserScope scope) => Task.CompletedTask;

        public Task Disconnect(long userId) => Task.CompletedTask;
    }

    private sealed class RecordingNotifications : INotificationService
    {
        public List<(long[] UserIds, string Type, long? TripId, long? ActorId, long? ReferenceId, bool AlreadyRead)> Notified { get; } = [];
        public List<(long UserId, long InviteId, long? TripId)> Handled { get; } = [];

        public Task<IReadOnlyList<Tagalong.Contracts.DTOs.NotificationDto>> GetForUser(
            long userId, bool unreadOnly, string? type, int limit) => throw new NotSupportedException();

        public Task<Tagalong.Contracts.Response.UnreadCountResponse> CountUnread(long userId) =>
            throw new NotSupportedException();

        public Task MarkRead(long userId, long notificationId) => throw new NotSupportedException();

        public Task<long> MarkAllRead(long userId) => throw new NotSupportedException();

        public Task Notify(IEnumerable<long> userIds, string type, string title, string? message = null,
            long? tripId = null, long? actorId = null, long? referenceId = null, bool alreadyRead = false)
        {
            Notified.Add((userIds.ToArray(), type, tripId, actorId, referenceId, alreadyRead));

            return Task.CompletedTask;
        }

        public Task MarkInviteHandled(long userId, long inviteId, long? tripId = null)
        {
            Handled.Add((userId, inviteId, tripId));

            return Task.CompletedTask;
        }
    }

    private static (InviteService Service, FakeInvites Invites, RecordingNotifications Notifications) Create(
        Dictionary<string, long>? logins = null)
    {
        var invites = new FakeInvites();
        var notifications = new RecordingNotifications();

        return (new InviteService(invites, new FakeUsers(logins ?? []), new FakeNotifier(), notifications, new StubTripKeys()),
            invites, notifications);
    }

    private static readonly DateTime Expires = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateDirect_NotifiesTheInvitedUser_WithTheSenderAndTheInvite()
    {
        var (service, invites, notifications) = Create(new() { ["hatice"] = 7 });
        invites.Created = [new DirectInvite(42, 9, "hatice", Expires)];

        await service.CreateDirect(3, new Tagalong.Contracts.Request.CreateDirectInviteRequest
        {
            TripId = 9,
            Recipients = ["hatice"]
        });

        var sent = Assert.Single(notifications.Notified);
        Assert.Equal([7L], sent.UserIds);
        Assert.Equal(NotificationType.InviteReceived, sent.Type);
        Assert.Equal(9L, sent.TripId);
        Assert.Equal(3L, sent.ActorId);
        Assert.Equal(42L, sent.ReferenceId);
    }

    [Fact]
    public async Task CreateDirect_NotifiesAPersonInvitedTwiceOnlyOnce()
    {
        var (service, invites, notifications) = Create(new() { ["hatice"] = 7, ["hatice@example.com"] = 7 });
        invites.Created =
        [
            new DirectInvite(42, 9, "hatice", Expires),
            new DirectInvite(43, 9, "hatice@example.com", Expires)
        ];

        await service.CreateDirect(3, new Tagalong.Contracts.Request.CreateDirectInviteRequest
        {
            TripId = 9,
            Recipients = ["hatice", "hatice@example.com"]
        });

        Assert.Single(notifications.Notified);
    }

    [Fact]
    public async Task CreateDirect_SkipsRecipientsThatAreNotUsers()
    {
        var (service, invites, notifications) = Create();
        invites.Created = [new DirectInvite(42, 9, "nobody", Expires)];

        await service.CreateDirect(3, new Tagalong.Contracts.Request.CreateDirectInviteRequest
        {
            TripId = 9,
            Recipients = ["nobody"]
        });

        Assert.Empty(notifications.Notified);
    }

    [Fact]
    public async Task AcceptDirect_MarksTheInvitesNotificationHandled_ForTheTripJoined()
    {
        var (service, invites, notifications) = Create();
        invites.Joined = new Trip(9, "Copenhagen weekend", null, null, null, null, null, 3, []);

        await service.AcceptDirect(7, 42);

        Assert.Equal([(7L, 42L, (long?)9)], notifications.Handled);
    }

    [Fact]
    public async Task AcceptDirect_AddsAReadYouJoinedEntryForTheUser()
    {
        var (service, invites, notifications) = Create();
        invites.Joined = new Trip(9, "Copenhagen weekend", null, null, null, null, null, 3, []);

        await service.AcceptDirect(7, 42);

        var joined = Assert.Single(notifications.Notified);
        Assert.Equal([7L], joined.UserIds);
        Assert.Equal(NotificationType.TripJoined, joined.Type);
        Assert.Equal(9L, joined.TripId);
        Assert.Equal(7L, joined.ActorId);
        Assert.Equal(9L, joined.ReferenceId);
        Assert.True(joined.AlreadyRead);
    }

    [Fact]
    public async Task AcceptLink_AddsAReadYouJoinedEntryForTheUser()
    {
        var (service, invites, notifications) = Create();
        invites.Joined = new Trip(9, "Copenhagen weekend", null, null, null, null, null, 3, []);

        await service.AcceptLink(7, "token");

        var joined = Assert.Single(notifications.Notified);
        Assert.Equal(NotificationType.TripJoined, joined.Type);
        Assert.True(joined.AlreadyRead);
    }

    [Fact]
    public async Task DeclineDirect_MarksTheInvitesNotificationHandled()
    {
        var (service, _, notifications) = Create();

        await service.DeclineDirect(7, 42);

        Assert.Equal([(7L, 42L, (long?)null)], notifications.Handled);
    }

    [Fact]
    public async Task WhenTheAnswerFails_TheNotificationIsLeftAlone()
    {
        var (service, invites, notifications) = Create();
        invites.AnswerError = new InvalidOperationException("expired");

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeclineDirect(7, 42));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AcceptDirect(7, 42));

        Assert.Empty(notifications.Handled);
    }
}
