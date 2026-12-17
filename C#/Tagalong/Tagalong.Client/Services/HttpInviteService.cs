using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

/// <summary>Invites through the WebApi.</summary>
public class HttpInviteService : IInviteService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;
    private readonly ApiCache cache;

    public HttpInviteService(HttpClient client, TokenStore tokenStore, ApiCache cache)
    {
        this.client = client;
        this.tokenStore = tokenStore;
        this.cache = cache;
    }

  
    /// <inheritdoc />
    public async Task<List<PendingInviteResponse>> GetPendingInvitesAsync()
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Get,
                "/api/users/invites/pending");

        List<PendingInviteResponse>? invites =
            await response.Content
                .ReadFromJsonAsync<List<PendingInviteResponse>>();

        return invites ?? new List<PendingInviteResponse>();
    }


    /// <inheritdoc />
    public async Task DeclineAsync(long inviteId)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
            tokenStore,
            HttpMethod.Post,
            $"/api/users/invites/{inviteId}/decline");
    }

    /// <inheritdoc />
    public async Task<List<DirectInviteResponse>> CreateDirectInviteAsync(
        CreateDirectInviteRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Post,
                "/api/invites/direct",
                request);

        List<DirectInviteResponse>? invites =
            await response.Content
                .ReadFromJsonAsync<List<DirectInviteResponse>>();

        return invites ?? throw new Exception(
            "Could not create direct invitation");
    }
    /// <inheritdoc />
    public async Task<InviteLinkResponse> CreateInviteLinkAsync(
        CreateInviteLinkRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Post,
                "/api/invites/links",
                request);

        InviteLinkResponse? invite =
            await response.Content
                .ReadFromJsonAsync<InviteLinkResponse>();

        return invite ?? throw new Exception(
            "Could not create invitation link.");
    }

    /// <inheritdoc />
    public async Task<TripResponse> AcceptDirectInviteAsync(long inviteId)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Post,
                $"/api/users/invites/{inviteId}/accept");

        TripResponse? trip =
            await response.Content.ReadFromJsonAsync<TripResponse>();

        if (trip is not null)
            cache.Invalidate(trip.Id, LiveScope.Trip);

        return trip ?? throw new Exception(
            "Could not accept invitation.");
    }

    /// <inheritdoc />
    public async Task<TripResponse> AcceptInviteLinkAsync(
        AcceptInviteLinkRequest request)
    {
        using HttpResponseMessage response =
            await client.SendAuthorizedAsync(
                tokenStore,
                HttpMethod.Post,
                "/api/invites/links/accept",
                request);

        TripResponse? trip =
            await response.Content.ReadFromJsonAsync<TripResponse>();

        if (trip is not null)
            cache.Invalidate(trip.Id, LiveScope.Trip);

        return trip ?? throw new Exception(
            "Could not accept invitation link.");
    }
    
}
