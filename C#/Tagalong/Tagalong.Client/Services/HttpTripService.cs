using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

/// <summary>Trips through the WebApi, with a cached list.</summary>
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

    // The API splits the trips into upcoming and ended ones. The app needs both, so a trip that
    // has ended can still be opened, for example to settle up in its budget.
    private async Task<List<TripDto>> FetchMyTripsAsync()
    {
        var upcoming = FetchTripsAsync("/api/trips");
        var ended = FetchTripsAsync("/api/trips?inactive=true");
        await Task.WhenAll(upcoming, ended);

        return [.. upcoming.Result, .. ended.Result];
    }

    private async Task<List<TripDto>> FetchTripsAsync(string url)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Get, url);

        List<TripDto>? trips = await response.Content.ReadFromJsonAsync<List<TripDto>>();
        return trips ?? new List<TripDto>();
    }

    /// <inheritdoc />
    public async Task<TripDto> CreateTripAsync(TripRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Post, "/api/trips", request);

        cache.InvalidateTrips();

        TripDto? createTrip = await response.Content.ReadFromJsonAsync<TripDto>();
        return createTrip ?? throw new Exception("Could not create trip");
    }

    /// <inheritdoc />
    public async Task DeleteTripAsync(int tripId)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Delete, $"/api/trips/{tripId}");

        cache.InvalidateAll(tripId);
    }

    /// <inheritdoc />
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
