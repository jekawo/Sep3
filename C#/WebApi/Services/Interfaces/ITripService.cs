using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Models.Trips;

namespace WebApi.Services.Interfaces;

/// <summary>Trips and their members.</summary>
public interface ITripService
{
    /// <summary>Creates a trip with the caller as organizer.</summary>
    Task<TripResponse> Create(long userId, CreateTripRequest request);

    /// <summary>Lists the caller's current trips, or the ended ones.</summary>
    /// <param name="userId">The calling user.</param>
    /// <param name="inactive">True returns only trips that have ended, false only those that have not.</param>
    /// <summary>Sets or removes the caller's personal budget for a trip.</summary>
    Task<IReadOnlyList<TripResponse>> GetTripsForUser(long userId, bool inactive);

    /// <summary>Sets the calling user's own budget for the trip.</summary>
    Task SetBudget(long userId, long tripId, SetBudgetRequest request);

    /// <summary>Replaces the trip's details. Any member may do so.</summary>
    Task<TripResponse> Update(long userId, long tripId, UpdateTripRequest request);

    /// <summary>Deletes the trip, if the user created it.</summary>
    /// <returns>The trip as it was, so its members can be told.</returns>
    Task<TripResponse> Delete(long userId, long tripId);
    
    /// <summary>Lists the members of a trip.</summary>
    Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId);
}
