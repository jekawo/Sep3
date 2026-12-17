using System.Net;
using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services;

/// <summary>Stay bookings through the WebApi.</summary>
public class HttpStayBookingService : IStayBookingService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpStayBookingService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    /// <inheritdoc />
    public async Task<StayBookingDto> CreateStayBookingAsync(
        int tripId, CreateStayBookingRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/trips/{tripId}/stays", request);

        StayBookingDto? stay =
            await response.Content.ReadFromJsonAsync<StayBookingDto>();

        return stay ?? throw new Exception("Could not create stay booking");
    }

    /// <inheritdoc />
    public async Task<List<StayBookingDto>> GetStayBookingsAsync(int tripId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/trips/{tripId}/stays");

        List<StayBookingDto>? stays =
            await response.Content.ReadFromJsonAsync<List<StayBookingDto>>();

        return stays ?? new List<StayBookingDto>();
    }

    /// <inheritdoc />
    public async Task<StayBookingDto?> GetStayBookingAsync(
        int tripId, int bookingId)
    {
        try
        {
            using HttpResponseMessage response = await client.SendAuthorizedAsync(
                tokenStore, HttpMethod.Get, $"/api/trips/{tripId}/stays/{bookingId}");

            return await response.Content.ReadFromJsonAsync<StayBookingDto>();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<StayBookingDto> UpdateStayBookingAsync(
        int tripId, int bookingId, UpdateStayBookingRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Put, $"/api/trips/{tripId}/stays/{bookingId}", request);

        StayBookingDto? stay =
            await response.Content.ReadFromJsonAsync<StayBookingDto>();

        return stay ?? throw new Exception("Could not update stay booking");
    }

    /// <inheritdoc />
    public async Task DeleteStayBookingAsync(int tripId, int bookingId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Delete, $"/api/trips/{tripId}/stays/{bookingId}");
    }
}