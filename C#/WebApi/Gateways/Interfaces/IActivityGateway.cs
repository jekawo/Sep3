using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>
/// The data server checks that the user is a member of the trip. A missing trip or activity,
/// or a user without access, results in an RpcException.
/// </summary>
public interface IActivityGateway
{
    Task<TripActivity> Create(long userId, ActivityCreation activity);
    Task<TripActivity> GetById(long userId, long activityId);
    Task<IReadOnlyList<TripActivity>> GetForTrip(long userId, long tripId);
    Task Update(long userId, TripActivity activity);
    Task Delete(long userId, long activityId);
}
