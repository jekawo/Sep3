namespace Tagalong.Contracts;

/// <summary>The messages the server can send to connected clients.</summary>
public interface IHubCallbacks
{
    /// <summary>A greeting from the SignalR demo.</summary>
    Task ReceiveGreeting(string name, string message);

    /// <summary>Data in part of a trip changed and should be fetched again.</summary>
    Task DataChanged(long tripId, LiveScope scope);

    /// <summary>Something changed for this user on another device or by someone else, such as a new invite.</summary>
    Task UserDataChanged(UserScope scope);

    /// <summary>The user is no longer a member of the trip and has been taken out of its group.</summary>
    Task RemovedFromTrip(long tripId);

    /// <summary>The session was logged out. The server has taken this connection out of every group.</summary>
    Task SessionEnded();
}
