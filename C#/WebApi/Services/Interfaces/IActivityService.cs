using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>All operations require the user to be a member of the activity's trip.</summary>
public interface IActivityService
{
    Task<ActivityResponse> Add(long userId, long tripId, CreateActivityRequest request);
    Task<ServiceResult<ActivityResponse>> Update(long userId, long activityId, UpdateActivityRequest request);
    Task<IReadOnlyList<ActivityResponse>> GetForTrip(long userId, long tripId);
    Task<ActivityResponse> GetById(long userId, long activityId);

    /// <summary>Only the one who suggested it may delete it, or anyone once that account is deleted.</summary>
    Task<ServiceResult> Delete(long userId, long activityId);

    /// <summary>Returns the activity as it looks after the vote.</summary>
    Task<ActivityResponse> Upvote(long userId, long activityId);

    /// <summary>Returns the activity as it looks after the vote is removed.</summary>
    Task<ActivityResponse> RemoveVote(long userId, long activityId);
}
