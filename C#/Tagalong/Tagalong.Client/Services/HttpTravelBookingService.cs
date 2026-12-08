using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services;

public class HttpTravelBookingService : ITravelBookingService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpTravelBookingService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    private static string TravelUrl(int tripId) => $"/api/trips/{tripId}/travel";
    private static string TravelUrl(int tripId, int bookingId) => $"/api/trips/{tripId}/travel/{bookingId}";

    public Task<List<TravelBookingDto>> GetTravelBookingsAsync(int tripId)
    {
        // TODO
        throw new NotImplementedException();
    }

    public Task<TravelBookingDto?> GetTravelBookingAsync(int tripId, int bookingId)
    {
        // TODO
        throw new NotImplementedException();
    }

    public Task<TravelBookingDto> CreateTravelBookingAsync(int tripId, CreateTravelBookingRequest request)
    {
        // TODO
        throw new NotImplementedException();
    }

    public Task<TravelBookingDto> UpdateTravelBookingAsync(int tripId, int bookingId, UpdateTravelBookingRequest request)
    {
        // TODO
        throw new NotImplementedException();
    }

    public Task DeleteTravelBookingAsync(int tripId, int bookingId)
    {
        // TODO
        throw new NotImplementedException();
    }
}
