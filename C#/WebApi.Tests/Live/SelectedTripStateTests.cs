using Tagalong.Client.Services;
using Tagalong.Contracts.DTOs;

namespace WebApi.Tests.Live;

/// <summary>Tests for SelectedTripState.</summary>
public class SelectedTripStateTests
{
    private static TripDto Trip(int id, int startDay) =>
        new() { Id = id, Name = $"Trip {id}", StartDate = new DateOnly(2030, 1, startDay) };

    [Fact]
    public void LiveTripId_WithOnlyOneTrip_IsThatTrip()
    {
        var state = new SelectedTripState();

        state.UpdateTrips([Trip(1, 5)]);

        Assert.Equal(1, state.LiveTripId);
    }

    [Fact]
    public void LiveTripId_WithSeveralTripsAndNoPick_IsNone()
    {
        var state = new SelectedTripState();

        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);

        Assert.Equal(1, state.SelectedTripId); // the soonest is shown, but not listened to
        Assert.Null(state.LiveTripId);
    }

    [Fact]
    public void LiveTripId_WithAManualPick_IsThePickedTrip()
    {
        var state = new SelectedTripState();
        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);

        state.Select(2);

        Assert.Equal(2, state.LiveTripId);
    }

    [Fact]
    public void LiveTripId_WithoutTrips_IsNone()
    {
        var state = new SelectedTripState();

        state.UpdateTrips([]);

        Assert.Null(state.LiveTripId);
    }

    [Fact]
    public void LiveTripId_WhenTheSecondTripArrives_StopsBeingTheOnlyTrip()
    {
        var state = new SelectedTripState();
        state.UpdateTrips([Trip(1, 5)]);

        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);

        Assert.Null(state.LiveTripId);
    }

    [Fact]
    public void UpdateTrips_WhenOnlyTheTripCountChanges_RaisesOnChange()
    {
        var state = new SelectedTripState();
        state.UpdateTrips([Trip(1, 5)]);
        var raised = 0;
        state.OnChange += () => raised++;

        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void UpdateTrips_WithNothingChanged_DoesNotRaiseOnChange()
    {
        var state = new SelectedTripState();
        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);
        var raised = 0;
        state.OnChange += () => raised++;

        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Forget_DropsAManualPickOfThatTrip()
    {
        var state = new SelectedTripState();
        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);
        state.Select(2);

        state.Forget(2);

        Assert.False(state.IsManual);
        Assert.Null(state.LiveTripId);
    }

    [Fact]
    public void Forget_AnotherTrip_KeepsTheManualPick()
    {
        var state = new SelectedTripState();
        state.UpdateTrips([Trip(1, 5), Trip(2, 6)]);
        state.Select(2);

        state.Forget(1);

        Assert.Equal(2, state.LiveTripId);
    }
}
