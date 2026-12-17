using System.Collections.Concurrent;

namespace WebApi.Services;

/// <summary>
/// The open hub connections: whose they are and which trip groups they joined. This lets the server
/// take a user, or one connection, out of the groups without the client's help.
/// </summary>
public class LiveConnections
{
    /// <summary>One open connection: its user and the trip groups it has joined.</summary>
    private sealed class Connection(long userId)
    {
        public long UserId { get; } = userId;

        public HashSet<long> Trips { get; } = [];
    }

    private readonly ConcurrentDictionary<string, Connection> connections = new();

    /// <summary>Registers a new connection for a user.</summary>
    public void Add(long userId, string connectionId) => connections[connectionId] = new Connection(userId);

    /// <summary>Forgets a closed connection.</summary>
    public void Remove(string connectionId) => connections.TryRemove(connectionId, out _);

    /// <summary>Whether the connection is still registered.</summary>
    public bool Contains(string connectionId) => connections.ContainsKey(connectionId);

    /// <summary>Records that a connection joined a trip's group.</summary>
    public void Joined(string connectionId, long tripId) => Change(connectionId, trips => trips.Add(tripId));

    /// <summary>Records that a connection left a trip's group.</summary>
    public void Left(string connectionId, long tripId) => Change(connectionId, trips => trips.Remove(tripId));

    /// <summary>The ids of all of a user's open connections.</summary>
    public IReadOnlyList<string> Of(long userId) =>
        connections.Where(pair => pair.Value.UserId == userId).Select(pair => pair.Key).ToList();

    /// <summary>The trips whose groups the connection has joined.</summary>
    public IReadOnlyList<long> TripsOf(string connectionId)
    {
        if (!connections.TryGetValue(connectionId, out var connection))
        {
            return [];
        }

        lock (connection.Trips)
        {
            return connection.Trips.ToList();
        }
    }

    private void Change(string connectionId, Action<HashSet<long>> change)
    {
        if (connections.TryGetValue(connectionId, out var connection))
        {
            lock (connection.Trips)
            {
                change(connection.Trips);
            }
        }
    }
}
