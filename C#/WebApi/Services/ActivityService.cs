using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

// Trip membership is checked by the data server, which is why the user id is passed along.
public class ActivityService(
    IActivityGateway activities,
    IVoteGateway votes,
    INotificationService notifications) : IActivityService
{
    public async Task<ActivityResponse> Add(long userId, long tripId, CreateActivityRequest request)
    {
        var activity = await activities.Create(userId, new ActivityCreation(
            tripId,
            request.Title,
            request.Description,
            request.Date,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.PricePerPerson,
            request.Category));

        // The activity is saved, so the others in the trip are told. This never throws.
        await notifications.NotifyTripMembers(
            userId, tripId, "ActivityAdded", "New activity", $"{request.Title} was suggested");

        return activity.ToResponse(userId);
    }

    public async Task<ServiceResult<ActivityResponse>> Update(long userId, long activityId,
        UpdateActivityRequest request)
    {
        var activity = await activities.GetById(userId, activityId);
        // Validate before changing anything, so a rejected request leaves the activity untouched.
        var validation = request.ValidateAgainst(activity);

        if (!validation.Succeeded)
        {
            return ServiceResult<ActivityResponse>.Failure(validation);
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            activity.Title = request.Title;
        }

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            activity.Description = request.Description;
        }

        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            activity.Location = request.Location;
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            activity.Category = request.Category;
        }

        activity.Date = request.Date ?? activity.Date;
        activity.StartTime = request.StartTime ?? activity.StartTime;
        activity.EndTime = request.EndTime ?? activity.EndTime;
        activity.PricePerPerson = request.PricePerPerson ?? activity.PricePerPerson;

        await activities.Update(userId, activity);

        return activity.ToResponse(userId);
    }

    public async Task<IReadOnlyList<ActivityResponse>> GetForTrip(long userId, long tripId)
    {
        var tripActivities = await activities.GetForTrip(userId, tripId);

        return tripActivities.Select(activity => activity.ToResponse(userId)).ToList();
    }

    public async Task<ActivityResponse> GetById(long userId, long activityId) =>
        (await activities.GetById(userId, activityId)).ToResponse(userId);

    public async Task<ActivityResponse> Upvote(long userId, long activityId)
    {
        await votes.Upvote(userId, activityId);

        return await GetById(userId, activityId);
    }

    public async Task<ActivityResponse> RemoveVote(long userId, long activityId)
    {
        await votes.Remove(userId, activityId);

        return await GetById(userId, activityId);
    }
}