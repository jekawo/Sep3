using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

/// <summary>Emergency contacts through the WebApi.</summary>
public class HttpEmergencyContactService(
    HttpClient client,
    TokenStore tokenStore,
    ApiCache cache) : IEmergencyContactService
{
    /// <inheritdoc />
    public Task<TripEmergencyContactsResponse> GetByTripAsync(long tripId) =>
        cache.GetOrAddAsync(ApiCache.Key(tripId, LiveScope.Contacts), () => FetchByTripAsync(tripId));

    private async Task<TripEmergencyContactsResponse> FetchByTripAsync(
        long tripId)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Get,
                $"/api/emergencycontacts/trips/{tripId}");

        var contacts = await response.Content
            .ReadFromJsonAsync<TripEmergencyContactsResponse>();

        return contacts
               ?? throw new InvalidOperationException(
                   "Could not load emergency contacts.");
    }

    /// <inheritdoc />
    public async Task<EmergencyContactDto> AddEmergencyContactAsync(
        AddEmergencyContactRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Post,
                "/api/emergencycontacts",
                request);

        var contact = await response.Content
            .ReadFromJsonAsync<EmergencyContactDto>();

        cache.InvalidateEveryTrip(LiveScope.Contacts);

        return contact
               ?? throw new InvalidOperationException(
                   "Could not add emergency contact.");
    }

    /// <inheritdoc />
    public async Task<EmergencyContactDto> UpdateEmergencyContactAsync(
        string currentPhone, UpdateEmergencyContactRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Put,
                $"/api/emergencycontacts/{Uri.EscapeDataString(currentPhone)}",
                request);

        var contact = await response.Content
            .ReadFromJsonAsync<EmergencyContactDto>();

        cache.InvalidateEveryTrip(LiveScope.Contacts);

        return contact
               ?? throw new InvalidOperationException(
                   "Could not update emergency contact.");
    }

    /// <inheritdoc />
    public async Task DeleteEmergencyContactAsync(string phone)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Delete,
                $"/api/emergencycontacts/{Uri.EscapeDataString(phone)}");

        cache.InvalidateEveryTrip(LiveScope.Contacts);
    }

    /// <inheritdoc />
    public async Task<List<EmergencyContactDto>> GetMineAsync()
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Get,
                "/api/emergencycontacts");

        var contacts = await response.Content
            .ReadFromJsonAsync<List<EmergencyContactDto>>();

        return contacts
               ?? throw new InvalidOperationException(
                   "Could not load your emergency contacts.");
    }
}