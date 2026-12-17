using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;

namespace WebApi.Services;

/// <summary>Pushes live updates to connected clients.</summary>
public interface ITripNotifier
{
    /// <summary>
    /// Tells everyone connected to the trip that the data in the scope changed, except the
    /// connection that made the request (it names itself in the <c>X-Connection-Id</c> header),
    /// since that client clears its own cache after its write.
    /// </summary>
    Task Changed(long tripId, LiveScope scope);

    /// <summary>
    /// Takes the user out of the trip's group on every connection and tells them. Call it after the
    /// membership has been removed, since joining again requires being a member.
    /// </summary>
    Task Boot(long tripId, long userId);

    /// <summary>
    /// Tells the user's other devices that something changed for them, such as a new invite.
    /// Like <see cref="Changed"/>, the calling connection is skipped.
    /// </summary>
    Task UserChanged(long userId, UserScope scope);

    /// <summary>
    /// Ends every live connection of the user, on all devices: each leaves every group and is told
    /// to close. Used when the user logs out.
    /// </summary>
    Task Disconnect(long userId);
}

// The server's side of the live updates: controllers call it after a write has succeeded.
public class TripNotifier(
    IHubContext<LiveHub, IHubCallbacks> hub,
    LiveConnections connections,
    IHttpContextAccessor httpContext) : ITripNotifier
{
    public const string ConnectionIdHeader = "X-Connection-Id";

    /// <inheritdoc />
    public Task Changed(long tripId, LiveScope scope)
    {
        var group = LiveHub.GroupName(tripId);
        var caller = httpContext.HttpContext?.Request.Headers[ConnectionIdHeader].ToString();

        return string.IsNullOrEmpty(caller)
            ? hub.Clients.Group(group).DataChanged(tripId, scope)
            : hub.Clients.GroupExcept(group, caller).DataChanged(tripId, scope);
    }

    /// <inheritdoc />
    public async Task Boot(long tripId, long userId)
    {
        foreach (var connectionId in connections.Of(userId))
        {
            await hub.Groups.RemoveFromGroupAsync(connectionId, LiveHub.GroupName(tripId));
            connections.Left(connectionId, tripId);
            await hub.Clients.Client(connectionId).RemovedFromTrip(tripId);
        }
    }

    /// <inheritdoc />
    public Task UserChanged(long userId, UserScope scope)
    {
        var group = LiveHub.UserGroupName(userId);
        var caller = httpContext.HttpContext?.Request.Headers[ConnectionIdHeader].ToString();

        return string.IsNullOrEmpty(caller)
            ? hub.Clients.Group(group).UserDataChanged(scope)
            : hub.Clients.GroupExcept(group, caller).UserDataChanged(scope);
    }

    /// <inheritdoc />
    public async Task Disconnect(long userId)
    {
        foreach (var connectionId in connections.Of(userId))
        {
            foreach (var tripId in connections.TripsOf(connectionId))
            {
                await hub.Groups.RemoveFromGroupAsync(connectionId, LiveHub.GroupName(tripId));
            }

            await hub.Groups.RemoveFromGroupAsync(connectionId, LiveHub.UserGroupName(userId));

            // From here the hub refuses this connection's calls.
            connections.Remove(connectionId);

            await hub.Clients.Client(connectionId).SessionEnded();
        }
    }
}
