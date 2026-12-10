namespace Tagalong.Contracts;

public interface ILiveHub
{
    Task<string> SayHello(string name);

    /// <summary>Starts receiving <see cref="IHubCallbacks.DataChanged"/> for the trip. Members only.</summary>
    Task JoinTrip(long tripId);

    Task LeaveTrip(long tripId);

    /// <summary>
    /// Tells everyone else in the trip's group that data changed. The caller is not told,
    /// because the caller clears its own cache once its write has succeeded. Members only.
    /// </summary>
    Task TriggerUpdate(long tripId, LiveScope scope);
}
