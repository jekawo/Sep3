using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Models.Trips;

namespace WebApi.Services.Interfaces;

public interface ITripService
{
    Task<TripResponse> Create(long userId, CreateTripRequest request);

    /// <param name="userId">The calling user.</param>
    /// <param name="inactive">True returns only trips that have ended, false only those that have not.</param>
    Task<IReadOnlyList<TripResponse>> GetTripsForUser(long userId, bool inactive);

    /// <summary>Sets the calling user's own budget for the trip.</summary>
    Task SetBudget(long userId, long tripId, SetBudgetRequest request);

    /// <summary>Replaces the trip's details. Any member may do so.</summary>
    Task<TripResponse> Update(long userId, long tripId, UpdateTripRequest request);

    /// <summary>Deletes the trip, if the user created it.</summary>
    /// <returns>The trip as it was, so its members can be told.</returns>
    Task<TripResponse> Delete(long userId, long tripId);
    
    Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId);
}
