using Microsoft.AspNetCore.Http;
using Tagalong.Contracts;
using WebApi.Services;

namespace WebApi.Tests.Live;

/// <summary>Tests for TripNotifier.</summary>
public class TripNotifierTests
{
    private readonly SentLog log = new();
    private readonly FakeGroups groups = new();
    private readonly LiveConnections connections = new();

    private TripNotifier Notifier(string? callerConnectionId = null)
    {
        var context = new DefaultHttpContext();

        if (callerConnectionId is not null)
        {
            context.Request.Headers[TripNotifier.ConnectionIdHeader] = callerConnectionId;
        }

        return new TripNotifier(
            new FakeHubContext(new FakeClients(log), groups),
            connections,
            new HttpContextAccessor { HttpContext = context });
    }

    [Fact]
    public async Task Changed_WithoutAConnectionHeader_GoesToTheWholeGroup()
    {
        await Notifier().Changed(5, LiveScope.Activities);

        Assert.Equal(["Group(trip-5): DataChanged 5 Activities"], log.Lines);
    }

    [Fact]
    public async Task Changed_SkipsTheConnectionThatMadeTheRequest()
    {
        await Notifier("caller-1").Changed(5, LiveScope.Expenses);

        Assert.Equal(["GroupExcept(trip-5,caller-1): DataChanged 5 Expenses"], log.Lines);
    }

    [Fact]
    public async Task Changed_WithoutAnHttpContext_GoesToTheWholeGroup()
    {
        var notifier = new TripNotifier(
            new FakeHubContext(new FakeClients(log), groups), connections, new HttpContextAccessor());

        await notifier.Changed(5, LiveScope.Budget);

        Assert.Equal(["Group(trip-5): DataChanged 5 Budget"], log.Lines);
    }

    [Fact]
    public async Task UserChanged_GoesToTheUsersGroupExceptTheCaller()
    {
        await Notifier("caller-1").UserChanged(7, UserScope.Invites);

        Assert.Equal(["GroupExcept(user-7,caller-1): UserDataChanged Invites"], log.Lines);
    }

    [Fact]
    public async Task UserChanged_WithoutAConnectionHeader_GoesToTheWholeUserGroup()
    {
        await Notifier().UserChanged(7, UserScope.Trips);

        Assert.Equal(["Group(user-7): UserDataChanged Trips"], log.Lines);
    }

    [Fact]
    public async Task Boot_TakesEveryConnectionOfTheUserOutOfTheTripAndTellsThem()
    {
        connections.Add(1, "a");
        connections.Add(1, "b");
        connections.Add(2, "other-user");
        foreach (var connection in new[] { "a", "b", "other-user" })
        {
            await groups.AddToGroupAsync(connection, LiveHub.GroupName(5));
            connections.Joined(connection, 5);
        }

        await Notifier().Boot(5, 1);

        Assert.False(groups.IsIn("a", "trip-5"));
        Assert.False(groups.IsIn("b", "trip-5"));
        Assert.True(groups.IsIn("other-user", "trip-5"));
        Assert.Empty(connections.TripsOf("a"));
        Assert.Equal([5L], connections.TripsOf("other-user"));
        Assert.Contains("Client(a): RemovedFromTrip 5", log.Lines);
        Assert.Contains("Client(b): RemovedFromTrip 5", log.Lines);
        Assert.DoesNotContain(log.Lines, line => line.Contains("other-user"));
    }

    [Fact]
    public async Task Boot_ForAUserWithoutConnections_DoesNothing()
    {
        await Notifier().Boot(5, 99);

        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task Disconnect_EndsAllConnectionsOfTheUserAndLeavesTheirGroups()
    {
        connections.Add(1, "phone");
        connections.Add(1, "laptop");
        connections.Add(2, "other-user");
        foreach (var (connection, userId) in new[] { ("phone", 1L), ("laptop", 1L), ("other-user", 2L) })
        {
            await groups.AddToGroupAsync(connection, LiveHub.UserGroupName(userId));
            await groups.AddToGroupAsync(connection, LiveHub.GroupName(5));
            connections.Joined(connection, 5);
        }

        await Notifier().Disconnect(1);

        Assert.False(connections.Contains("phone"));
        Assert.False(connections.Contains("laptop"));
        Assert.True(connections.Contains("other-user"));
        Assert.False(groups.IsIn("phone", "trip-5"));
        Assert.False(groups.IsIn("laptop", "user-1"));
        Assert.True(groups.IsIn("other-user", "trip-5"));
        Assert.Contains("Client(phone): SessionEnded", log.Lines);
        Assert.Contains("Client(laptop): SessionEnded", log.Lines);
        Assert.DoesNotContain(log.Lines, line => line.Contains("other-user"));
    }
}
