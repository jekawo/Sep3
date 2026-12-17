using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Validates travel bookings and checks who may change them.</summary>
public class TravelBookingService(ITravelBookingGateway travelBookings, ITripGateway trips,
    IFileService fileService)
    : ITravelBookingService
{
    private const string NotFoundMessage = "The travel does not exist.";

    /// <inheritdoc />
    public async Task<ServiceResult<TravelBookingDto>> Add(long userId, long tripId,
        CreateTravelBookingRequest request)
    {
        if (await FindTravellerNotOnTrip(userId, tripId, request) is { } failure)
        {
            return failure;
        }

        var booking = await travelBookings.Create(userId, tripId, ToDetails(request));

        return booking.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TravelBookingDto>> GetForTrip(long userId, long tripId)
    {
        var bookings = await travelBookings.GetForTrip(userId, tripId);

        return bookings.Select(booking => booking.ToResponse()).ToList();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<TravelBookingDto>> GetById(long userId, long tripId, long bookingId)
    {
        var booking = await travelBookings.GetById(userId, bookingId);

        // Otherwise /trips/1/travel/7 could show a booking from another trip.
        if (booking.TripId != tripId)
        {
            return Failure(ServiceResult.NotFound(NotFoundMessage));
        }

        return booking.ToResponse();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<TravelBookingDto>> Update(long userId, long tripId, long bookingId,
        UpdateTravelBookingRequest request)
    {
        if (await CheckCanEdit(userId, tripId, bookingId) is { } editFailure)
        {
            return Failure(editFailure);
        }

        if (await FindTravellerNotOnTrip(userId, tripId, request) is { } failure)
        {
            return failure;
        }

        var booking = await travelBookings.Update(userId, bookingId, ToDetails(request));

        return booking.ToResponse();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> Delete(long userId, long tripId, long bookingId)
    {
        if (await CheckCanEdit(userId, tripId, bookingId) is { } failure)
        {
            return failure;
        }

        var files = await fileService.GetStoredFileNames(userId, bookingId, AttachmentBookingType.Travel);

        await travelBookings.Delete(userId, bookingId);
        fileService.DeleteStoredFiles(files);

        return ServiceResult.Success();
    }

    // Null when the user may change the booking, otherwise the reason they may not.
    private async Task<ServiceResult?> CheckCanEdit(long userId, long tripId, long bookingId)
    {
        var booking = await travelBookings.GetById(userId, bookingId);

        if (booking.TripId != tripId)
        {
            return ServiceResult.NotFound(NotFoundMessage);
        }

        return EditRules.CanEdit(userId, booking.CreatedBy.Id, booking.CreatedBy.IsDeleted)
            ? null
            : ServiceResult.Forbidden();
    }

    // Null when everyone ticked is on the trip. Fails with PERMISSION_DENIED (403) when the user
    // is not a member of the trip.
    private async Task<ServiceResult<TravelBookingDto>?> FindTravellerNotOnTrip(long userId, long tripId,
        CreateTravelBookingRequest request)
    {
        var members = await trips.GetMembers(userId, tripId);
        var memberIds = members.Select(member => member.Id).ToHashSet();

        return request.TravellerIds.All(memberIds.Contains)
            ? null
            : Failure(ServiceResult.Invalid("Everyone travelling must be on the trip."));
    }

    // Trims the text. An agreement is a meet-up plan without a ticket, so its reference is dropped.
    private static TravelBookingDetails ToDetails(CreateTravelBookingRequest request) => new(
        request.Kind,
        // Validate has checked that these are set.
        request.Transport!.Value,
        request.From.Trim(),
        request.To?.Trim(),
        request.Date!.Value,
        request.DepartureTime,
        request.ArrivalTime,
        request.Place?.Trim(),
        request.Kind == TravelKind.Agreement ? null : request.Reference?.Trim(),
        request.Comment?.Trim(),
        request.TravellerIds.Distinct().ToList());

    private static ServiceResult<TravelBookingDto> Failure(ServiceResult failure) =>
        ServiceResult<TravelBookingDto>.Failure(failure);
}
