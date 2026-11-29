using System.Net.Http.Json;
using Tagalong.Contracts.DTOs;
using Tagalong.Client.Services.Interfaces;

namespace Tagalong.Client.Services;

public class HttpActivityService : IActivityService
{
    private readonly HttpClient client;

    public HttpActivityService(HttpClient client)
    {
        this.client = client;
    }
    public async Task<ActivityDto> CreateActivityAsync(
        int tripId, CreateActivityRequest request)
    {
        HttpResponseMessage response =
            await client.PostAsJsonAsync($"/trips/{tripId}/activity", request);
        
        response.EnsureSuccessStatusCode();

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not create activity");
    }

    public async Task<List<ActivityDto>> GetActivitiesAsync(int tripId)
    {
        List<ActivityDto>? activities =
            await client.GetFromJsonAsync<List<ActivityDto>>($"/trips/{tripId}/activities");

        return activities ?? new List<ActivityDto>();
    }

    public async Task<ActivityDto> VoteAsync(int activityId)
    {
        HttpResponseMessage response =
            await client.PostAsync($"/activities/{activityId}/vote", null);

        response.EnsureSuccessStatusCode();

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not vote on activity");
    }

    public async Task<ActivityDto> RemoveVoteAsync(int activityId)
    {
        HttpResponseMessage response =
            await client.DeleteAsync($"/activities/{activityId}/vote");

        response.EnsureSuccessStatusCode();

        ActivityDto? activity =
            await response.Content.ReadFromJsonAsync<ActivityDto>();

        return activity ?? throw new Exception("Could not remove vote");
    }
}