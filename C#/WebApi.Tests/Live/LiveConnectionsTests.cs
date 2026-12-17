using WebApi.Services;

namespace WebApi.Tests.Live;

/// <summary>Tests for LiveConnections.</summary>
public class LiveConnectionsTests
{
    [Fact]
    public void Add_MakesTheConnectionKnownAndListedForItsUser()
    {
        var connections = new LiveConnections();

        connections.Add(1, "a");
        connections.Add(1, "b");
        connections.Add(2, "c");

        Assert.True(connections.Contains("a"));
        Assert.Equal(["a", "b"], connections.Of(1).Order());
        Assert.Equal(["c"], connections.Of(2));
    }

    [Fact]
    public void Remove_ForgetsTheConnection()
    {
        var connections = new LiveConnections();
        connections.Add(1, "a");

        connections.Remove("a");

        Assert.False(connections.Contains("a"));
        Assert.Empty(connections.Of(1));
    }

    [Fact]
    public void JoinedAndLeft_TrackTheTripsOfAConnection()
    {
        var connections = new LiveConnections();
        connections.Add(1, "a");

        connections.Joined("a", 10);
        connections.Joined("a", 11);
        connections.Left("a", 10);

        Assert.Equal([11L], connections.TripsOf("a"));
    }

    [Fact]
    public void TripsOf_AnUnknownConnection_IsEmptyAndJoiningIsIgnored()
    {
        var connections = new LiveConnections();

        connections.Joined("ghost", 10);

        Assert.Empty(connections.TripsOf("ghost"));
        Assert.False(connections.Contains("ghost"));
    }

    [Fact]
    public void Add_WithTheSameIdAgain_StartsWithNoTrips()
    {
        var connections = new LiveConnections();
        connections.Add(1, "a");
        connections.Joined("a", 10);

        connections.Add(1, "a");

        Assert.Empty(connections.TripsOf("a"));
    }
}
