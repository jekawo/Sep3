using Grpc.Core;
using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services;

namespace WebApi.Tests.Live;

/// <summary>Tests for LiveHub.</summary>
public class LiveHubTests
{
    private sealed class FakeTrips : ITripGateway
    {
        public Dictionary<long, List<Participant>> Members { get; } = new();

        public RpcException? Error { get; set; }

        public Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId)
        {
            if (Error is not null)
            {
                return Task.FromException<IReadOnlyList<Participant>>(Error);
            }

            IReadOnlyList<Participant> members = Members.GetValueOrDefault(tripId) ?? [];
            return Task.FromResult(members);
        }

        public Task<Trip> Create(TripCreation trip) => throw new NotImplementedException();
        public Task<Trip> Update(long userId, TripUpdate trip) => throw new NotImplementedException();
        public Task<IReadOnlyList<string>> Delete(long userId, long tripId) => throw new NotImplementedException();
        public Task<IReadOnlyList<Trip>> GetForUser(long userId) => throw new NotImplementedException();
        public Task SetMemberBudget(long userId, long tripId, decimal? budget) => throw new NotImplementedException();
    }

    private readonly FakeTrips trips = new();
    private readonly LiveConnections connections = new();
    private readonly FakeGroups groups = new();
    private readonly SentLog log = new();

    private LiveHub HubFor(string connectionId, long userId) => new(trips, connections)
    {
        Context = new FakeCallerContext(connectionId, userId),
        Groups = groups,
        Clients = new FakeClients(log)
    };

    private async Task<LiveHub> ConnectedHub(string connectionId, long userId)
    {
        var hub = HubFor(connectionId, userId);
        await hub.OnConnectedAsync();
        return hub;
    }

    [Fact]
    public async Task OnConnected_TracksTheConnectionAndJoinsTheUsersGroup()
    {
        await ConnectedHub("c1", 1);

        Assert.True(connections.Contains("c1"));
        Assert.True(groups.IsIn("c1", "user-1"));
    }

    [Fact]
    public async Task OnDisconnected_ForgetsTheConnection()
    {
        var hub = await ConnectedHub("c1", 1);

        await hub.OnDisconnectedAsync(null);

        Assert.False(connections.Contains("c1"));
    }

    [Fact]
    public async Task JoinTrip_AsAMember_JoinsTheGroupAndTracksIt()
    {
        trips.Members[5] = [new Participant(1, "ann")];
        var hub = await ConnectedHub("c1", 1);

        await hub.JoinTrip(5);

        Assert.True(groups.IsIn("c1", "trip-5"));
        Assert.Equal([5L], connections.TripsOf("c1"));
    }

    [Fact]
    public async Task JoinTrip_AsANonMember_IsRefused()
    {
        trips.Members[5] = [new Participant(2, "bob")];
        var hub = await ConnectedHub("c1", 1);

        await Assert.ThrowsAsync<HubException>(() => hub.JoinTrip(5));

        Assert.False(groups.IsIn("c1", "trip-5"));
        Assert.Empty(connections.TripsOf("c1"));
    }

    [Theory]
    [InlineData(StatusCode.PermissionDenied)]
    [InlineData(StatusCode.NotFound)]
    public async Task JoinTrip_WhenTheDataServerRefuses_IsRefused(StatusCode code)
    {
        trips.Error = new RpcException(new Status(code, "no"));
        var hub = await ConnectedHub("c1", 1);

        await Assert.ThrowsAsync<HubException>(() => hub.JoinTrip(5));

        Assert.False(groups.IsIn("c1", "trip-5"));
    }

    [Fact]
    public async Task JoinTrip_WhenTheDataServerFailsOtherwise_DoesNotHideTheError()
    {
        trips.Error = new RpcException(new Status(StatusCode.Unavailable, "down"));
        var hub = await ConnectedHub("c1", 1);

        await Assert.ThrowsAsync<RpcException>(() => hub.JoinTrip(5));
    }

    [Fact]
    public async Task JoinTrip_OnAConnectionTheServerEnded_IsRefused()
    {
        trips.Members[5] = [new Participant(1, "ann")];
        var hub = HubFor("c1", 1); // never connected, like a connection removed on logout

        await Assert.ThrowsAsync<HubException>(() => hub.JoinTrip(5));

        Assert.False(groups.IsIn("c1", "trip-5"));
    }

    [Fact]
    public async Task LeaveTrip_LeavesTheGroupAndStopsTracking()
    {
        trips.Members[5] = [new Participant(1, "ann")];
        var hub = await ConnectedHub("c1", 1);
        await hub.JoinTrip(5);

        await hub.LeaveTrip(5);

        Assert.False(groups.IsIn("c1", "trip-5"));
        Assert.Empty(connections.TripsOf("c1"));
    }

    [Fact]
    public async Task TriggerUpdate_AsAMember_TellsOthersInTheGroup()
    {
        trips.Members[5] = [new Participant(1, "ann")];
        var hub = await ConnectedHub("c1", 1);

        await hub.TriggerUpdate(5, LiveScope.Expenses);

        Assert.Equal(["OthersInGroup(trip-5): DataChanged 5 Expenses"], log.Lines);
    }

    [Fact]
    public async Task TriggerUpdate_AsANonMember_IsRefusedAndSendsNothing()
    {
        trips.Members[5] = [new Participant(2, "bob")];
        var hub = await ConnectedHub("c1", 1);

        await Assert.ThrowsAsync<HubException>(() => hub.TriggerUpdate(5, LiveScope.Trip));

        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task TriggerUpdate_OnAConnectionTheServerEnded_IsRefused()
    {
        trips.Members[5] = [new Participant(1, "ann")];
        var hub = HubFor("c1", 1);

        await Assert.ThrowsAsync<HubException>(() => hub.TriggerUpdate(5, LiveScope.Trip));

        Assert.Empty(log.Lines);
    }
}
