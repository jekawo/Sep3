using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpActivityService : IActivityService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpActivityService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    public async Task<ActivityDto> CreateActivityAsync(
        int tripId, CreateActivityRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/trips/{tripId}/activities", request);

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not create activity");
    }

    public async Task<List<ActivityDto>> GetActivitiesAsync(int tripId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/trips/{tripId}/activities");

        List<ActivityDto>? activities =
            await response.Content.ReadFromJsonAsync<List<ActivityDto>>();

        return activities ?? new List<ActivityDto>();
    }

    public async Task<ActivityDto> GetActivityByIdAsync(int activityId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/activities/{activityId}");

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not get activity");
    }
    
    public async Task<ActivityDto> UpdateActivityAsync(
        int activityId, UpdateActivityRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Put, $"/api/activities/{activityId}", request);

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not update activity");
    }
    
    public async Task<ActivityDto> VoteAsync(int activityId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/activities/{activityId}/vote");

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not vote on activity");
    }

    public async Task<ActivityDto> RemoveVoteAsync(int activityId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Delete, $"/api/activities/{activityId}/vote");

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not remove vote");
    }
    
    
}
