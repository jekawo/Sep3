using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

public class HttpEmergencyContactService(
    HttpClient client,
    TokenStore tokenStore,
    ApiCache cache) : IEmergencyContactService
{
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