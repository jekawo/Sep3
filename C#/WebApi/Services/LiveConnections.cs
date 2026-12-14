using System.Collections.Concurrent;

namespace WebApi.Services;

/// <summary>
/// The open hub connections: whose they are and which trip groups they joined. This lets the server
/// take a user, or one connection, out of the groups without the client's help.
/// </summary>
public class LiveConnections
{
    private sealed class Connection(long userId)
    {
        public long UserId { get; } = userId;

        public HashSet<long> Trips { get; } = [];
    }

    private readonly ConcurrentDictionary<string, Connection> connections = new();

    public void Add(long userId, string connectionId) => connections[connectionId] = new Connection(userId);

    public void Remove(string connectionId) => connections.TryRemove(connectionId, out _);

    public bool Contains(string connectionId) => connections.ContainsKey(connectionId);

    public void Joined(string connectionId, long tripId) => Change(connectionId, trips => trips.Add(tripId));

    public void Left(string connectionId, long tripId) => Change(connectionId, trips => trips.Remove(tripId));

    public IReadOnlyList<string> Of(long userId) =>
        connections.Where(pair => pair.Value.UserId == userId).Select(pair => pair.Key).ToList();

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
