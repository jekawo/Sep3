using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

public interface ITripGateway
{
    /// <summary>Creates the trip with the creator as its first member.</summary>
    Task<Trip> Create(TripCreation trip);

    Task<IReadOnlyList<Trip>> GetForUser(long userId);

    /// <summary>Sets the user's own budget for the trip. A null budget removes it.</summary>
    Task SetMemberBudget(long userId, long tripId, decimal? budget);
}
