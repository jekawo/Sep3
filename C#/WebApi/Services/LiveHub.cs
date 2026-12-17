using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;

namespace WebApi.Services;

// Only callers with a valid token can connect. Inside the hub, Context.User describes the caller.
[Authorize]
public class LiveHub(ITripGateway trips, LiveConnections connections) : Hub<IHubCallbacks>, ILiveHub
{
    /// <summary>The name of the SignalR group of a trip.</summary>
    public static string GroupName(long tripId) => $"trip-{tripId}";

    // Everything for one user, on all their devices.
    public static string UserGroupName(long userId) => $"user-{userId}";

    /// <summary>Registers the connection and adds it to the caller's own user group.</summary>
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User!.GetUserId();

        connections.Add(userId, Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroupName(userId));

        await base.OnConnectedAsync();
    }

    /// <summary>Forgets the connection.</summary>
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(Context.ConnectionId);

        return base.OnDisconnectedAsync(exception);
    }

    /// <inheritdoc />
    public async Task<string> SayHello(string name)
    {
        var message = $"Hello {name}";

        await Clients.Others.ReceiveGreeting(name, message);

        return message;
    }

    /// <inheritdoc />
    public async Task JoinTrip(long tripId)
    {
        await RequireMember(tripId);

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(tripId));
        connections.Joined(Context.ConnectionId, tripId);
    }

    /// <inheritdoc />
    public async Task LeaveTrip(long tripId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(tripId));
        connections.Left(Context.ConnectionId, tripId);
    }

    /// <inheritdoc />
    public async Task TriggerUpdate(long tripId, LiveScope scope)
    {
        await RequireMember(tripId);

        await Clients.OthersInGroup(GroupName(tripId)).DataChanged(tripId, scope);
    }

    // Without this anyone could listen to, or fake updates for, any trip.
    private async Task RequireMember(long tripId)
    {
        // A connection the server ended (logout) may still be open for a moment.
        if (!connections.Contains(Context.ConnectionId))
        {
            throw new HubException("The session has ended.");
        }

        var userId = Context.User!.GetUserId();

        try
        {
            var members = await trips.GetMembers(userId, tripId);

            if (members.All(member => member.Id != userId))
            {
                throw new HubException("You are not a member of this trip.");
            }
        }
        catch (RpcException e) when (e.StatusCode is StatusCode.PermissionDenied or StatusCode.NotFound)
        {
            throw new HubException("You are not a member of this trip.");
        }
    }
}
