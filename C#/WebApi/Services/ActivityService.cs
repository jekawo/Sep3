using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

// Trip membership is checked by the data server, which is why the user id is passed along.
public class ActivityService(IActivityGateway activities, IVoteGateway votes) : IActivityService
{
    /// <inheritdoc />
    public async Task<ActivityResponse> Add(long userId, long tripId, CreateActivityRequest request)
    {
        var activity = await activities.Create(userId, new ActivityCreation(
            tripId,
            request.Title,
            request.Description,
            request.Link,
            request.Date,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.PricePerPerson,
            request.Category));

        return activity.ToResponse(userId);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ActivityResponse>> Update(long userId, long activityId,
        UpdateActivityRequest request)
    {
        var activity = await activities.GetById(userId, activityId);

        activity.Title = request.Title;
        activity.Description = request.Description;
        activity.Link = request.Link;
        activity.Location = request.Location;
        activity.Category = request.Category;
        activity.Date = request.Date;
        activity.StartTime = request.StartTime;
        activity.EndTime = request.EndTime;
        activity.PricePerPerson = request.PricePerPerson;
        
        await activities.Update(userId, activity);
        return await GetById(userId, activityId);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ActivityResponse>> GetForTrip(long userId, long tripId)
    {
        var tripActivities = await activities.GetForTrip(userId, tripId);

        return tripActivities.Select(activity => activity.ToResponse(userId)).ToList();
    }

    /// <inheritdoc />
    public async Task<ActivityResponse> GetById(long userId, long activityId) =>
        (await activities.GetById(userId, activityId)).ToResponse(userId);

    /// <inheritdoc />
    public async Task<ServiceResult> Delete(long userId, long activityId)
    {
        var activity = await activities.GetById(userId, activityId);

        if (!EditRules.CanEdit(userId, activity.SuggestedBy.Id, activity.SuggestedBy.IsDeleted))
        {
            return ServiceResult.Forbidden();
        }

        await activities.Delete(userId, activityId);

        return ServiceResult.Success();
    }

    /// <inheritdoc />
    public async Task<ActivityResponse> Upvote(long userId, long activityId)
    {
        await votes.Upvote(userId, activityId);

        return await GetById(userId, activityId);
    }

    /// <inheritdoc />
    public async Task<ActivityResponse> RemoveVote(long userId, long activityId)
    {
        await votes.Remove(userId, activityId);

        return await GetById(userId, activityId);
    }
}
