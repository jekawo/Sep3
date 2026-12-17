namespace Tagalong.Contracts;

/// <summary>The methods clients can call on the live update hub.</summary>
public interface ILiveHub
{
    /// <summary>SignalR demo: greets the other clients.</summary>
    Task<string> SayHello(string name);

    /// <summary>Starts receiving <see cref="IHubCallbacks.DataChanged"/> for the trip. Members only.</summary>
    Task JoinTrip(long tripId);

    /// <summary>Stops receiving updates for the trip.</summary>
    Task LeaveTrip(long tripId);

    /// <summary>
    /// Tells everyone else in the trip's group that data changed. The caller is not told,
    /// because the caller clears its own cache once its write has succeeded. Members only.
    /// </summary>
    Task TriggerUpdate(long tripId, LiveScope scope);
}
