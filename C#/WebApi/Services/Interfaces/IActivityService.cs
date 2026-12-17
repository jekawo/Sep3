using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>All operations require the user to be a member of the activity's trip.</summary>
public interface IActivityService
{
    /// <summary>Adds an activity to a trip.</summary>
    Task<ActivityResponse> Add(long userId, long tripId, CreateActivityRequest request);
    /// <summary>Updates an activity, if the caller may edit it.</summary>
    Task<ServiceResult<ActivityResponse>> Update(long userId, long activityId, UpdateActivityRequest request);
    /// <summary>Lists a trip's activities as seen by the caller.</summary>
    Task<IReadOnlyList<ActivityResponse>> GetForTrip(long userId, long tripId);
    /// <summary>Returns one activity as seen by the caller.</summary>
    Task<ActivityResponse> GetById(long userId, long activityId);

    /// <summary>Deletes an activity, if the caller may edit it.</summary>
    /// <summary>Only the one who suggested it may delete it, or anyone once that account is deleted.</summary>
    /// <summary>Adds the caller's vote and returns the updated activity.</summary>
    Task<ServiceResult> Delete(long userId, long activityId);
/// <summary>Removes the caller's vote and returns the updated activity.</summary>

    /// <summary>Returns the activity as it looks after the vote.</summary>
    Task<ActivityResponse> Upvote(long userId, long activityId);

    /// <summary>Returns the activity as it looks after the vote is removed.</summary>
    Task<ActivityResponse> RemoveVote(long userId, long activityId);
}
