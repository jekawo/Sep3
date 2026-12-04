using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

public class HttpEmergencyContactService(
    HttpClient client,
    TokenStore tokenStore) : IEmergencyContactService
{
    public async Task<TripEmergencyContactsResponse> GetByTripAsync(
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
}