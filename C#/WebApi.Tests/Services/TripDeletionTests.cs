using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;
using WebApi.Services.Interfaces;
using WebApi.Controllers;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services;
using Xunit;

namespace WebApi.Tests.Services;

/// <summary>Tests for TripDeletion.</summary>
public class TripDeletionTests
{
    private sealed class FakeTrips : ITripGateway
    {
        public List<(long UserId, long TripId)> Deleted { get; } = [];
        public bool Refuse { get; set; }
        public List<string> StoredFileNames { get; } = ["a.bin", "b.bin"];

        public Task<IReadOnlyList<Trip>> GetForUser(long userId) =>
            Task.FromResult<IReadOnlyList<Trip>>(
                [new(7, "Rome", null, null, null, null, null, 1, [new(1, "anna"), new(2, "bo")])]);

        public Task<IReadOnlyList<string>> Delete(long userId, long tripId)
        {
            if (Refuse) throw new InvalidOperationException("refused");
            Deleted.Add((userId, tripId));
            return Task.FromResult<IReadOnlyList<string>>(StoredFileNames);
        }

        public List<(long UserId, TripUpdate Trip)> Updated { get; } = [];

        public Task<Trip> Update(long userId, TripUpdate trip)
        {
            Updated.Add((userId, trip));
            return Task.FromResult(new Trip(trip.TripId, trip.Title, "kept", trip.Destination,
                trip.StartDate, trip.EndDate, trip.Budget, 1, [new(1, "anna"), new(2, "bo")]));
        }

        public Task<Trip> Create(TripCreation trip) => throw new NotImplementedException();
        public Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId) => throw new NotImplementedException();
        public Task SetMemberBudget(long userId, long tripId, decimal? budget) => throw new NotImplementedException();
    }

    private sealed class RecordingNotifier : ITripNotifier
    {
        public List<string> Calls { get; } = [];

        public Task Changed(long tripId, LiveScope scope)
        {
            Calls.Add($"changed {tripId} {scope}");
            return Task.CompletedTask;
        }

        public Task Disconnect(long userId) => throw new NotImplementedException();

        public Task Boot(long tripId, long userId)
        {
            Calls.Add($"boot {tripId} {userId}");
            return Task.CompletedTask;
        }

        public Task UserChanged(long userId, UserScope scope)
        {
            Calls.Add($"{scope} {userId}");
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingNotifications : INotificationService
    {
        public List<(long[] UserIds, string Type, string? Message, long? TripId, long? ActorId)> Sent { get; } = [];

        public Task Notify(
            IEnumerable<long> userIds, string type, string title, string? message = null, long? tripId = null,
            long? actorId = null, long? referenceId = null, bool alreadyRead = false)
        {
            Sent.Add((userIds.ToArray(), type, message, tripId, actorId));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NotificationDto>> GetForUser(long userId, bool unreadOnly, string? type, int limit) =>
            throw new NotImplementedException();
        public Task<UnreadCountResponse> CountUnread(long userId) => throw new NotImplementedException();
        public Task MarkRead(long userId, long notificationId) => throw new NotImplementedException();
        public Task<long> MarkAllRead(long userId) => throw new NotImplementedException();
        public Task MarkInviteHandled(long userId, long inviteId, long? tripId = null) =>
            throw new NotImplementedException();
    }

    private readonly RecordingNotifications notifications = new();
    private readonly FakeTrips trips = new();
    private readonly RecordingNotifier notifier = new();
    private readonly RecordingFiles files = new();

    private TripsController Controller() =>
        new(new TripService(trips, new StubTripKeys(), files, NullLogger<TripService>.Instance), notifier, notifications)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1")], "test"))
                }
            }
        };

    [Fact]
    public async Task Delete_RemovesTheTripAndTellsEveryMember()
    {
        var result = await Controller().DeleteTrip(7);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal([(1L, 7L)], trips.Deleted);
        Assert.Equal(["a.bin", "b.bin"], files.Deleted);
        Assert.Equal(["boot 7 1", "Trips 1", "boot 7 2", "Trips 2"], notifier.Calls);

        // Only the others are notified, without a trip id.
        var sent = Assert.Single(notifications.Sent);
        Assert.Equal([2L], sent.UserIds);
        Assert.Equal((NotificationType.TripDeleted, "anna deleted Rome", null, 1L),
            (sent.Type, sent.Message, sent.TripId, sent.ActorId));
    }

    [Fact]
    public async Task Delete_TellsNobodyWhenTheDeleteFails()
    {
        trips.Refuse = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Controller().DeleteTrip(7));

        Assert.Empty(files.Deleted);
        Assert.Empty(notifier.Calls);
        Assert.Empty(notifications.Sent);
    }

    [Fact]
    public async Task Update_PassesTheDetailsOnAndTellsEveryMember()
    {
        var start = new DateOnly(2027, 3, 1);

        var result = await Controller().UpdateTrip(7,
            new() { Title = "Rome", Destination = "Italy", StartDate = start, Budget = 500 });

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal([(1L, new TripUpdate(7, "Rome", "Italy", start, null, 500))], trips.Updated);
        Assert.Equal(["changed 7 Trip", "Trips 1", "Trips 2"], notifier.Calls);
    }

    [Theory]
    [InlineData("", 1, 2, 0)]
    [InlineData("Rome", 2, 1, 0)]
    [InlineData("Rome", 1, 2, -1)]
    public async Task Update_RefusesInvalidDetails(string title, int startDay, int endDay, int budget)
    {
        var result = await Controller().UpdateTrip(7, new()
        {
            Title = title,
            StartDate = new DateOnly(2027, 3, startDay),
            EndDate = new DateOnly(2027, 3, endDay),
            Budget = budget
        });

        Assert.IsType<UnprocessableEntityObjectResult>(result);
        Assert.Empty(trips.Updated);
        Assert.Empty(notifier.Calls);
    }
}
