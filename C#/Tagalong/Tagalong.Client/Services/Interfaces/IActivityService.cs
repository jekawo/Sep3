using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>Activities and votes.</summary>
public interface IActivityService
{
        Task<ActivityDto> CreateActivityAsync(
        int tripId, CreateActivityRequest request);

        /// <summary>Lists a trip's activities.</summary>
        Task<List<ActivityDto>> GetActivitiesAsync(int tripId);
        /// <summary>Returns one activity.</summary>
        Task<ActivityDto> GetActivityByIdAsync(int activityId);
        Task<ActivityDto> UpdateActivityAsync(
                int activityId, UpdateActivityRequest request);
        /// <summary>Deletes an activity.</summary>
        Task DeleteActivityAsync(int tripId, int activityId);
        Task<ActivityDto> VoteAsync(int activityId);       // returns the updated activity
        Task<ActivityDto> RemoveVoteAsync(int activityId); // returns the updated activity
}
