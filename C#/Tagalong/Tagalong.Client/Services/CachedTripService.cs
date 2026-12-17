using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

/// <summary>
/// Keeps the user's trip list for a short time, so moving between Activities, Budget and the
/// other pages does not ask the API for the same list every time.
/// </summary>
/// <remarks>
/// The list is loaded again when it is older than <see cref="MaxAge"/>, when another user logs
/// in, when a page asks for a refresh (My trips always does), and after this user creates or
/// changes a trip. Changes other people make, such as someone joining a trip, show up once
/// the list is loaded again.
/// </remarks>
public class CachedTripService(HttpTripService api, CurrentUser me) : ITripService
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(60);

    // One load at a time: pages that ask at the same moment share the result.
    private readonly SemaphoreSlim gate = new(1, 1);

    private List<TripDto>? trips;
    private long loadedForUser;
    private DateTime loadedAt;

    /// <inheritdoc />
    public async Task<List<TripDto>> GetMyTripsAsync(bool refresh = false)
    {
        await gate.WaitAsync();
        try
        {
            var userId = me.Id;
            if (refresh || trips is null || loadedForUser != userId ||
                DateTime.UtcNow - loadedAt > MaxAge)
            {
                trips = await api.GetMyTripsAsync();
                loadedForUser = userId;
                loadedAt = DateTime.UtcNow;
            }

            // A copy, so a page that changes its list does not change the cached one.
            return new List<TripDto>(trips);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<TripDto> CreateTripAsync(TripRequest request)
    {
        var trip = await api.CreateTripAsync(request);
        Forget();
        return trip;
    }

    /// <inheritdoc />
    public async Task<TripDto> UpdateTripAsync(int tripId, TripRequest request)
    {
        var trip = await api.UpdateTripAsync(tripId, request);
        Forget();
        return trip;
    }

    /// <inheritdoc />
    public async Task DeleteTripAsync(int tripId)
    {
        await api.DeleteTripAsync(tripId);
        Forget();
    }

    private void Forget() => trips = null;
}
