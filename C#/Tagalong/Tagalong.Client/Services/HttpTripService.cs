using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpTripService : ITripService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;
    private readonly ApiCache cache;

    public HttpTripService(HttpClient client, TokenStore tokenStore, ApiCache cache)
    {
        this.client = client;
        this.tokenStore = tokenStore;
        this.cache = cache;
    }

    // Always asks the API. CachedTripService decides when to call this.
    public async Task<List<TripDto>> GetMyTripsAsync(bool refresh = false)
    {
        // A copy, so a page changing its list does not change the cached one.
        return new List<TripDto>(await cache.GetOrAddAsync(ApiCache.TripListKey, FetchMyTripsAsync));
    }

    private async Task<List<TripDto>> FetchMyTripsAsync()
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Get, "/api/trips");

        List<TripDto>? trips = await response.Content.ReadFromJsonAsync<List<TripDto>>();
        return trips ?? new List<TripDto>();
    }

    public async Task<TripDto> CreateTripAsync(TripRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Post, "/api/trips", request);

        cache.InvalidateTrips();

        TripDto? createTrip = await response.Content.ReadFromJsonAsync<TripDto>();
        return createTrip ?? throw new Exception("Could not create trip");
    }

    public async Task DeleteTripAsync(int tripId)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Delete, $"/api/trips/{tripId}");

        cache.InvalidateAll(tripId);
    }

    public async Task<TripDto> UpdateTripAsync(
        int tripId, TripRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Put, $"/api/trips/{tripId}", request);

        cache.Invalidate(tripId, LiveScope.Trip);

        TripDto? updatedTrip =
            await response.Content.ReadFromJsonAsync<TripDto>();

        return updatedTrip ?? throw new Exception("Could not update trip");
    }
}
