using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;
using Grpc.Core;

namespace WebApi.Services;

/// <summary>Trips and their members.</summary>
public class TripService(
    ITripGateway trips,
    ITripKeyService tripKeys,
    IFileService files,
    ILogger<TripService> logger) : ITripService
{
    /// <inheritdoc />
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

    /// <inheritdoc />
    public Task SetBudget(long userId, long tripId, SetBudgetRequest request) =>
        trips.SetMemberBudget(userId, tripId, request.Budget);

    /// <inheritdoc />
    public async Task<TripResponse> Update(long userId, long tripId, UpdateTripRequest request)
    {
        var trip = await trips.Update(userId, new TripUpdate(
            tripId,
            request.Title,
            request.Destination,
            request.StartDate,
            request.EndDate,
            request.Budget));

        return trip.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TripResponse> Delete(long userId, long tripId)
    {
        // Looked up first, since the trip and its members are gone afterwards.
        var trip = (await trips.GetForUser(userId)).FirstOrDefault(t => t.Id == tripId);

        // Refuses anyone but the organizer, so the trip was found when this returns.
        var storedFileNames = await trips.Delete(userId, tripId);

        // The attachments went with the trip, but their files did not.
        files.DeleteStoredFiles(storedFileNames);

        return trip!.ToResponse();
    }

    /// <inheritdoc />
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
    
    /// <inheritdoc />
    public Task<IReadOnlyList<Participant>> GetMembers(long userId, long tripId) =>
        trips.GetMembers(userId, tripId);
}
