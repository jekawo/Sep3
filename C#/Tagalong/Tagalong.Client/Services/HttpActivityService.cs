using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpActivityService : IActivityService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;
    private readonly ApiCache cache;

    public HttpActivityService(HttpClient client, TokenStore tokenStore, ApiCache cache)
    {
        this.client = client;
        this.tokenStore = tokenStore;
        this.cache = cache;
    }

    public async Task<ActivityDto> CreateActivityAsync(
        int tripId, CreateActivityRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/trips/{tripId}/activities", request);

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        cache.Invalidate(tripId, LiveScope.Activities);

        return activity ?? throw new Exception("Could not create activity");
    }

    public async Task<List<ActivityDto>> GetActivitiesAsync(int tripId)
    {
        return new List<ActivityDto>(await cache.GetOrAddAsync(
            ApiCache.Key(tripId, LiveScope.Activities), () => FetchActivitiesAsync(tripId)));
    }

    private async Task<List<ActivityDto>> FetchActivitiesAsync(int tripId)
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

        if (activity is not null)
            cache.Invalidate(activity.TripId, LiveScope.Activities);

        return activity ?? throw new Exception("Could not update activity");
    }

    public async Task DeleteActivityAsync(int tripId, int activityId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Delete, $"/api/activities/{activityId}");

        cache.Invalidate(tripId, LiveScope.Activities);
    }
    
    public async Task<ActivityDto> VoteAsync(int activityId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/activities/{activityId}/vote");

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        if (activity is not null)
            cache.Invalidate(activity.TripId, LiveScope.Activities);

        return activity ?? throw new Exception("Could not vote on activity");
    }

    public async Task<ActivityDto> RemoveVoteAsync(int activityId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Delete, $"/api/activities/{activityId}/vote");

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        if (activity is not null)
            cache.Invalidate(activity.TripId, LiveScope.Activities);

        return activity ?? throw new Exception("Could not remove vote");
    }
    
    
}
