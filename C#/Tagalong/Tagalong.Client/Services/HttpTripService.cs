using System.Net.Http.Json;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpTripService : ITripService
{
    private readonly HttpClient client;
    
    public HttpTripService(HttpClient client)
    {
        this.client = client;
    }
    
    public async Task<List<TripDto>> GetMyTripsAsync()
    {
        List<TripDto>? trips =
            await client.GetFromJsonAsync<List<TripDto>>("/trips");

        return trips ?? new List<TripDto>();
    }
    
    public async Task<TripDto> CreateTripAsync(TripRequest request)
    {
        HttpResponseMessage response =
            await client.PostAsJsonAsync("/trips/new", request);
        
        response.EnsureSuccessStatusCode();

        TripDto? createTrip = await response.Content.ReadFromJsonAsync<TripDto>();
        return createTrip ?? throw new Exception("Could not create trip");    }
    
    public async Task<TripDto> UpdateTripAsync(
        int tripId, TripRequest request)
    {
        HttpResponseMessage response =
            await client.PutAsJsonAsync($"/api/trip/{tripId}", request);

        response.EnsureSuccessStatusCode();

        TripDto? updatedTrip =
            await response.Content.ReadFromJsonAsync<TripDto>();

        return updatedTrip ?? throw new Exception("Could not update trip");
    }
}


