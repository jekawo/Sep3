using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;
using Grpc.Core;

namespace WebApi.Services;

public class TripService(
    ITripGateway trips,
    ITripKeyService tripKeys,
    ILogger<TripService> logger) : ITripService
{
    public async Task<TripResponse> Create(long userId, CreateTripRequest request)
    {
        var trip = await trips.Create(new TripCreation(
            request.Title,
            request.Description,
            request.Destination,
            request.StartDate,
            request.EndDate,
            request.Budget,
            userId));

        // The trip exists even if this fails, and the key is then created when first needed.
        // Failing the request would make the client create the trip again.
        try
        {
            await tripKeys.GetKey(userId, trip.Id);
        }
        catch (RpcException exception)
        {
            logger.LogError(exception, "Could not create the key for trip {TripId}.", trip.Id);
        }

        return trip.ToResponse();
    }

    public Task SetBudget(long userId, long tripId, SetBudgetRequest request) =>
        trips.SetMemberBudget(userId, tripId, request.Budget);

    public async Task<IReadOnlyList<TripResponse>> GetTripsForUser(long userId, bool inactive)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var userTrips = await trips.GetForUser(userId);

        // "Has the trip ended?" must equal the flag: inactive = true keeps ended trips,
        // inactive = false keeps the rest, including trips ending today (in UTC)
        // and trips without an end date.
        return userTrips
            .Where(trip => (trip.EndDate < today) == inactive)
            // False sorts before true, so trips without a start date come last.
            .OrderBy(trip => trip.StartDate is null)
            .ThenBy(trip => trip.StartDate)
            .Select(trip => trip.ToResponse())
            .ToList();
    }
}
