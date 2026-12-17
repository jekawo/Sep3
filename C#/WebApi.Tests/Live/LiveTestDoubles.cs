using System.Security.Claims;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;
using WebApi.Services;

namespace WebApi.Tests.Live;

/// <summary>Everything the fake hub was asked to send, as "target: call" lines.</summary>
public sealed class SentLog
{
    public List<string> Lines { get; } = [];

    public void Add(string target, string call) => Lines.Add($"{target}: {call}");
}

/// <summary>Test double that records which messages a connection was sent.</summary>
public sealed class RecordingCallbacks(string target, SentLog log) : IHubCallbacks
{
    public Task ReceiveGreeting(string name, string message)
    {
        log.Add(target, $"ReceiveGreeting {name}");
        return Task.CompletedTask;
    }

    public Task DataChanged(long tripId, LiveScope scope)
    {
        log.Add(target, $"DataChanged {tripId} {scope}");
        return Task.CompletedTask;
    }

    public Task UserDataChanged(UserScope scope)
    {
        log.Add(target, $"UserDataChanged {scope}");
        return Task.CompletedTask;
    }

    public Task RemovedFromTrip(long tripId)
    {
        log.Add(target, $"RemovedFromTrip {tripId}");
        return Task.CompletedTask;
    }

    public Task SessionEnded()
    {
        log.Add(target, "SessionEnded");
        return Task.CompletedTask;
    }
}

/// <summary>Records who each message is addressed to, e.g. "GroupExcept(trip-1,c1)".</summary>
public sealed class FakeClients(SentLog log) : IHubCallerClients<IHubCallbacks>
{
    private IHubCallbacks To(string target) => new RecordingCallbacks(target, log);

    private static string Join(IReadOnlyList<string> ids) => string.Join(",", ids);

    public IHubCallbacks All => To("All");
    public IHubCallbacks Caller => To("Caller");
    public IHubCallbacks Others => To("Others");
    public IHubCallbacks AllExcept(IReadOnlyList<string> excludedConnectionIds) => To($"AllExcept({Join(excludedConnectionIds)})");
    public IHubCallbacks Client(string connectionId) => To($"Client({connectionId})");
    public IHubCallbacks Clients(IReadOnlyList<string> connectionIds) => To($"Clients({Join(connectionIds)})");
    public IHubCallbacks Group(string groupName) => To($"Group({groupName})");
    public IHubCallbacks Groups(IReadOnlyList<string> groupNames) => To($"Groups({Join(groupNames)})");
    public IHubCallbacks GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) =>
        To($"GroupExcept({groupName},{Join(excludedConnectionIds)})");
    public IHubCallbacks OthersInGroup(string groupName) => To($"OthersInGroup({groupName})");
    public IHubCallbacks User(string userId) => To($"User({userId})");
    public IHubCallbacks Users(IReadOnlyList<string> userIds) => To($"Users({Join(userIds)})");
}

/// <summary>Test double that keeps group membership in memory.</summary>
public sealed class FakeGroups : IGroupManager
{
    private readonly HashSet<(string Connection, string Group)> members = [];

    public bool IsIn(string connectionId, string group) => members.Contains((connectionId, group));

    public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
    {
        members.Add((connectionId, groupName));
        return Task.CompletedTask;
    }

    public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
    {
        members.Remove((connectionId, groupName));
        return Task.CompletedTask;
    }
}

/// <summary>Test double for sending messages from outside the hub.</summary>
public sealed class FakeHubContext(FakeClients clients, FakeGroups groups) : IHubContext<LiveHub, IHubCallbacks>
{
    public IHubClients<IHubCallbacks> Clients { get; } = new HubClientsAdapter(clients);

    public IGroupManager Groups { get; } = groups;

    // IHubContext uses IHubClients, which FakeClients also implements; this keeps the type honest.
    private sealed class HubClientsAdapter(FakeClients inner) : IHubClients<IHubCallbacks>
    {
        public IHubCallbacks All => inner.All;
        public IHubCallbacks AllExcept(IReadOnlyList<string> ids) => inner.AllExcept(ids);
        public IHubCallbacks Client(string id) => inner.Client(id);
        public IHubCallbacks Clients(IReadOnlyList<string> ids) => inner.Clients(ids);
        public IHubCallbacks Group(string name) => inner.Group(name);
        public IHubCallbacks Groups(IReadOnlyList<string> names) => inner.Groups(names);
        public IHubCallbacks GroupExcept(string name, IReadOnlyList<string> ids) => inner.GroupExcept(name, ids);
        public IHubCallbacks User(string id) => inner.User(id);
        public IHubCallbacks Users(IReadOnlyList<string> ids) => inner.Users(ids);
    }
}

/// <summary>Test double for the connection calling the hub.</summary>
public sealed class FakeCallerContext(string connectionId, long userId) : HubCallerContext
{
    public override string ConnectionId => connectionId;
    public override string? UserIdentifier => userId.ToString();
    public override ClaimsPrincipal? User { get; } =
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"));
    public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
    public override IFeatureCollection Features { get; } = new FeatureCollection();
    public override CancellationToken ConnectionAborted => CancellationToken.None;
    public override void Abort() { }
}
