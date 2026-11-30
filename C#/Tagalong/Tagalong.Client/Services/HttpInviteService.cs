using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpInviteService : IInviteService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpInviteService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    public async Task<List<InviteDto>> GetPendingInvitesAsync()
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, "/api/users/invites/pending");

        List<InviteDto>? invites = await response.Content.ReadFromJsonAsync<List<InviteDto>>();
        return invites ?? new List<InviteDto>();
    }

    public async Task DeclineAsync(int inviteId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/users/invites/{inviteId}/decline");
    }
}
