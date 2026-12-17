using System.Net;
using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services;

/// <summary>Travel bookings through the WebApi.</summary>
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

    /// <inheritdoc />
    public async Task<List<TravelBookingDto>> GetTravelBookingsAsync(int tripId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, TravelUrl(tripId));

        List<TravelBookingDto>? travelBookings =
            await response.Content.ReadFromJsonAsync<List<TravelBookingDto>>();

        return travelBookings ?? new List<TravelBookingDto>();
    }

    /// <inheritdoc />
    public async Task<TravelBookingDto?> GetTravelBookingAsync(int tripId, int bookingId)
    {
        try
        {
            using HttpResponseMessage response = await client.SendAuthorizedAsync(
                tokenStore, HttpMethod.Get, TravelUrl(tripId, bookingId));

            return await response.Content.ReadFromJsonAsync<TravelBookingDto>();
        }
        // SendAuthorizedAsync throws on a 404, but the page wants null so it can show "not found".
        // Any other error (403, 500, server down) still throws.
        catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<TravelBookingDto> CreateTravelBookingAsync(int tripId, CreateTravelBookingRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, TravelUrl(tripId), request);

        TravelBookingDto? travelBooking =
            await response.Content.ReadFromJsonAsync<TravelBookingDto>();

        return travelBooking ?? throw new Exception("Could not create travel");
    }

    /// <inheritdoc />
    public async Task<TravelBookingDto> UpdateTravelBookingAsync(int tripId, int bookingId, UpdateTravelBookingRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Put, TravelUrl(tripId, bookingId), request);

        TravelBookingDto? travelBooking =
            await response.Content.ReadFromJsonAsync<TravelBookingDto>();

        return travelBooking ?? throw new Exception("Could not update travel");
    }

    /// <inheritdoc />
    public async Task DeleteTravelBookingAsync(int tripId, int bookingId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Delete, TravelUrl(tripId, bookingId));
    }
}
