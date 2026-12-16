using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services.Interfaces;

public interface IActivityService
{
        Task<ActivityDto> CreateActivityAsync(
        int tripId, CreateActivityRequest request);

        Task<List<ActivityDto>> GetActivitiesAsync(int tripId);
        Task<ActivityDto> GetActivityByIdAsync(int activityId);
        Task<ActivityDto> UpdateActivityAsync(
                int activityId, UpdateActivityRequest request);
        Task DeleteActivityAsync(int tripId, int activityId);
        Task<ActivityDto> VoteAsync(int activityId);       // returns the updated activity
        Task<ActivityDto> RemoveVoteAsync(int activityId); // returns the updated activity
}
