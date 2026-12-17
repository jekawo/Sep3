using System.Collections.Concurrent;
using Tagalong.Contracts;

namespace Tagalong.Client.Services;

/// <summary>
/// Remembers WebApi responses until they are known to be out of date. Keys are
/// <c>trips</c> or <c>trip:{tripId}:{scope}</c>, so a change can drop exactly the part it touches.
/// </summary>
public class ApiCache
{
    private const string TripsKey = "trips";

    private readonly ConcurrentDictionary<string, Lazy<Task<object>>> entries = new();

    /// <summary>The cache key of one scope of a trip.</summary>
    public static string Key(long tripId, LiveScope scope) => $"trip:{tripId}:{scope}";

    public static string TripListKey => TripsKey;

    /// <summary>
    /// The cached value, or the result of <paramref name="fetch"/>, which is then cached.
    /// Callers asking for the same key at the same time share one request.
    /// A failed request is not cached.
    /// </summary>
    public async Task<T> GetOrAddAsync<T>(string key, Func<Task<T>> fetch)
    {
        var entry = entries.GetOrAdd(key, _ => new Lazy<Task<object>>(async () => (await fetch())!));

        try
        {
            return (T)await entry.Value;
        }
        catch
        {
            entries.TryRemove(new KeyValuePair<string, Lazy<Task<object>>>(key, entry));
            throw;
        }
    }

    /// <summary>
    /// Drops what the scope covers. A scope this client does not know (from a newer server) could
    /// cover anything, so it drops everything.
    /// </summary>
    public void Invalidate(long tripId, LiveScope scope)
    {
        if (!Enum.IsDefined(scope))
        {
            Clear();
            return;
        }

        if (scope == LiveScope.Trip)
        {
            // Members or details changed: the list of trips, and everything else about this trip.
            entries.TryRemove(TripsKey, out _);
            RemoveWithPrefix($"trip:{tripId}:");
            return;
        }

        RemoveWithPrefix(Key(tripId, scope));
    }

    /// <summary>Drops everything about a trip the user is no longer part of.</summary>
    public void InvalidateAll(long tripId)
    {
        entries.TryRemove(TripsKey, out _);
        RemoveWithPrefix($"trip:{tripId}:");
    }

    /// <summary>Drops the cached list of trips.</summary>
    public void InvalidateTrips() => entries.TryRemove(TripsKey, out _);

    /// <summary>Drops one scope in every trip, e.g. your own emergency contacts show up on all of them.</summary>
    public void InvalidateEveryTrip(LiveScope scope)
    {
        foreach (var key in entries.Keys.Where(key => key.EndsWith($":{scope}", StringComparison.Ordinal)))
        {
            entries.TryRemove(key, out _);
        }
    }

    /// <summary>Drops everything.</summary>
    public void Clear() => entries.Clear();

    private void RemoveWithPrefix(string prefix)
    {
        foreach (var key in entries.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)))
        {
            entries.TryRemove(key, out _);
        }
    }
}
