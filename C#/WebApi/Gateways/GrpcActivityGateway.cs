using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcActivityGateway(Proto.ActivityService.ActivityServiceClient client) : IActivityGateway
{
    public async Task<TripActivity> Create(long userId, ActivityCreation activity)
    {
        var created = await client.CreateActivityAsync(activity.ToProto(userId));

        // A new activity has no votes yet.
        return created.ToModel();
    }

    public async Task<TripActivity> GetById(long userId, long activityId)
    {
        var response = await client.GetActivityAsync(
            new Proto.GetActivityRequest { RequestingUserId = userId, ActivityId = activityId });

        return response.ToModel();
    }

    public async Task<IReadOnlyList<TripActivity>> GetForTrip(long userId, long tripId)
    {
        var response = await client.ListActivitiesAsync(
            new Proto.ListActivitiesRequest { RequestingUserId = userId, TripId = tripId });

        return response.Activities.Select(activity => activity.ToModel()).ToList();
    }

    public async Task Update(long userId, TripActivity activity)
    {
        await client.UpdateActivityAsync(activity.ToProto(userId));
    }

    public async Task Delete(long userId, long activityId)
    {
        await client.DeleteActivityAsync(
            new Proto.DeleteActivityRequest { RequestingUserId = userId, ActivityId = activityId });
    }
}
