using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpTripService : ITripService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpTripService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    // Always asks the API. CachedTripService decides when to call this.
    public async Task<List<TripDto>> GetMyTripsAsync(bool refresh = false)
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

        TripDto? createTrip = await response.Content.ReadFromJsonAsync<TripDto>();
        return createTrip ?? throw new Exception("Could not create trip");
    }

    // TODO: the WebApi has no endpoint for updating a trip yet, so this call fails.
    public async Task<TripDto> UpdateTripAsync(
        int tripId, TripRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(tokenStore, HttpMethod.Put, $"/api/trips/{tripId}", request);

        TripDto? updatedTrip =
            await response.Content.ReadFromJsonAsync<TripDto>();

        return updatedTrip ?? throw new Exception("Could not update trip");
    }
}
