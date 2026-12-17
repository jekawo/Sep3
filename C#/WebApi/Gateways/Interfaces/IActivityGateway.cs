using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>
/// The data server checks that the user is a member of the trip. A missing trip or activity,
/// or a user without access, results in an RpcException.
/// </summary>
public interface IActivityGateway
{
    /// <summary>Stores a new activity and returns it.</summary>
    Task<TripActivity> Create(long userId, ActivityCreation activity);
    /// <summary>Returns one activity.</summary>
    Task<TripActivity> GetById(long userId, long activityId);
    /// <summary>Lists a trip's activities.</summary>
    Task<IReadOnlyList<TripActivity>> GetForTrip(long userId, long tripId);
    /// <summary>Saves changes to an activity.</summary>
    Task Update(long userId, TripActivity activity);
    /// <summary>Deletes an activity.</summary>
    Task Delete(long userId, long activityId);
}
