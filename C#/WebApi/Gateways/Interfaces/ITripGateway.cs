using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to trips and memberships in the data server.</summary>
public interface ITripGateway
{
    /// <summary>Creates the trip with the creator as its first member.</summary>
    Task<Trip> Create(TripCreation trip);

    /// <summary>Lists the trips the user is a member of.</summary>
    Task<IReadOnlyList<Trip>> GetForUser(long userId);

    /// <summary>The trip's members. Fails with an RpcException when the user is not a member.</summary>
    Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId);

    /// <summary>Sets the user's own budget for the trip. A null budget removes it.</summary>
    Task SetMemberBudget(long userId, long tripId, decimal? budget);

    /// <summary>Replaces the trip's details. Fails with an RpcException when the user is not a member.</summary>
    Task<Trip> Update(long userId, TripUpdate trip);

    /// <summary>Deletes the trip. Fails with an RpcException unless the user created it.</summary>
    /// <returns>The names of the attachment files the trip had, for the caller to remove.</returns>
    Task<IReadOnlyList<string>> Delete(long userId, long tripId);
}
