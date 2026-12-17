using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Trips and memberships, stored by the data server.</summary>
public class GrpcTripGateway(Proto.TripService.TripServiceClient client) : ITripGateway
{
    /// <inheritdoc />
    public async Task<Trip> Create(TripCreation trip) =>
        (await client.CreateTripAsync(trip.ToProto())).ToModel();

    /// <inheritdoc />
    public async Task<IReadOnlyList<Trip>> GetForUser(long userId)
    {
        var response = await client.ListTripsForUserAsync(
            new Proto.ListTripsForUserRequest { RequestingUserId = userId });

        return response.Trips.Select(trip => trip.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId)
    {
        var response = await client.ListMembersAsync(
            new Proto.ListMembersRequest { RequestingUserId = userId, TripId = tripId });

        return response.Members.Select(member => new Participant(member.UserId, member.Username)).ToList();
    }

    /// <inheritdoc />
    public async Task<Trip> Update(long userId, TripUpdate trip) =>
        (await client.UpdateTripAsync(trip.ToProto(userId))).ToModel();

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> Delete(long userId, long tripId)
    {
        var result = await client.DeleteTripAsync(
            new Proto.DeleteTripRequest { RequestingUserId = userId, TripId = tripId });

        return result.StoredFileNames.ToList();
    }

    /// <inheritdoc />
    public async Task SetMemberBudget(long userId, long tripId, decimal? budget)
    {
        var request = new Proto.SetMemberBudgetRequest { RequestingUserId = userId, TripId = tripId };

        // An optional field that is never assigned means "no budget".
        if (budget is { } value)
        {
            request.Budget = (double)value;
        }

        await client.SetMemberBudgetAsync(request);
    }
}
