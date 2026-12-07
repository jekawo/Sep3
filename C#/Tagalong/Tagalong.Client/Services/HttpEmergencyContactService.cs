using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services;

public class HttpEmergencyContactService : IEmergencyContactService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpEmergencyContactService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    public async Task<EmergencyContactDto> AddEmergencyContactAsync(
        AddEmergencyContactRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, "/api/emergency-contacts", request);

        EmergencyContactDto? contact =
            await response.Content.ReadFromJsonAsync<EmergencyContactDto>();

        return contact ?? throw new Exception("Could not add emergency contact");
    }
}