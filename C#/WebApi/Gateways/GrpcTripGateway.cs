using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcTripGateway(Proto.TripService.TripServiceClient client) : ITripGateway
{
    public async Task<Trip> Create(TripCreation trip) =>
        (await client.CreateTripAsync(trip.ToProto())).ToModel();

    public async Task<IReadOnlyList<Trip>> GetForUser(long userId)
    {
        var response = await client.ListTripsForUserAsync(
            new Proto.ListTripsForUserRequest { RequestingUserId = userId });

        return response.Trips.Select(trip => trip.ToModel()).ToList();
    }

    public async Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId)
    {
        var response = await client.ListMembersAsync(
            new Proto.ListMembersRequest { RequestingUserId = userId, TripId = tripId });

        return response.Members.Select(member => new Participant(member.UserId, member.Username)).ToList();
    }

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
