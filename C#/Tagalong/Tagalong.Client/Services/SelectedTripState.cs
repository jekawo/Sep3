using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;


public class SelectedTripState
{
    public int? ManualTripId { get; private set; }

    public int? DefaultTripId { get; private set; }

    public int? SelectedTripId => ManualTripId ?? DefaultTripId;

    private int tripCount;

    /// <summary>The trip to get live updates for: the one picked by hand, or the user's only trip.</summary>
    public int? LiveTripId => ManualTripId ?? (tripCount == 1 ? DefaultTripId : null);

    public bool IsManual => ManualTripId is not null;

    public event Action? OnChange;

    public void Select(int tripId)
    {
        if (ManualTripId == tripId) return;
        ManualTripId = tripId;
        OnChange?.Invoke();
    }

    public void Unselect()
    {
        if (ManualTripId is null) return;
        ManualTripId = null;
        OnChange?.Invoke();
    }
    
    public void Clear()
    {
        if (ManualTripId is null && DefaultTripId is null) return;
        ManualTripId = null;
        DefaultTripId = null;
        OnChange?.Invoke();
    }

    /// <summary>Drops the selection when it is a trip the user was removed from.</summary>
    public void Forget(long tripId)
    {
        if (ManualTripId == tripId) Unselect();
    }

    public void UpdateTrips(IEnumerable<TripDto> trips)
    {
        var list = trips.ToList();
        var newDefault = SortByDate(list).FirstOrDefault()?.Id;
        var newManual = ManualTripId is not null && list.Any(t => t.Id == ManualTripId) ? ManualTripId : null;

        if (newDefault == DefaultTripId && newManual == ManualTripId && list.Count == tripCount) return;

        tripCount = list.Count;
        DefaultTripId = newDefault;
        ManualTripId = newManual;
        OnChange?.Invoke();
    }
    
    public List<TripDto> OrderForDisplay(IEnumerable<TripDto> trips)
    {
        var sorted = SortByDate(trips).ToList();
        if (ManualTripId is null) return sorted;

        var chosen = sorted.FirstOrDefault(t => t.Id == ManualTripId);
        if (chosen is null) return sorted;

        sorted.Remove(chosen);
        sorted.Insert(0, chosen);
        return sorted;
    }

    /// <summary>Has the trip ended? The same rule as the API: the end date is before today (UTC).</summary>
    public static bool IsPast(TripDto trip) =>
        trip.EndDate < DateOnly.FromDateTime(DateTime.UtcNow);

    // Ended trips come last, so they are never picked over an upcoming one.
    private static IEnumerable<TripDto> SortByDate(IEnumerable<TripDto> trips) =>
        trips.OrderBy(IsPast)
             .ThenBy(t => t.StartDate is null)
             .ThenBy(t => t.StartDate)
             .ThenBy(t => t.Name);
}