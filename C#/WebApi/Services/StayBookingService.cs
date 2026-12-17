using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Validates accommodation bookings and checks who may change them.</summary>
public class StayBookingService(
    IStayBookingGateway stays,
    ITripGateway trips,
    IFileService fileService) : IStayBookingService
{
    /// <inheritdoc />
    public async Task<ServiceResult<StayBookingResponse>> Add(
        long userId, long tripId, CreateStayBookingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Invalid("Name is required.");
        }

        if (request.CheckIn is not { } checkIn ||
            request.CheckOut is not { } checkOut)
        {
            return Invalid("Check-in and check-out are required.");
        }

        if (checkOut <= checkIn)
        {
            return Invalid("Checkout must be after checkin.");
        }

        if (request.Price is < 0)
        {
            return Invalid("Price cannot be negative.");
        }

        if (request.GuestIds is null || request.GuestIds.Count == 0)
        {
            return Invalid("Select at least one guest.");
        }

        var members = await trips.GetMembers(userId, tripId);
        var memberIds = members.Select(member => member.Id).ToHashSet();

        if (request.GuestIds.Any(guestId =>
                !memberIds.Contains(guestId)))
        {
            return Invalid("Guests must be members of the trip.");
        }

        var stay = await stays.Create(userId,
            new StayBookingCreation(tripId,
                request.Name.Trim(),
                request.Address,
                checkIn,
                checkOut,
                request.Reference,
                request.Price,
                request.Comment,
                userId,
                request.GuestIds.Distinct().ToList()));

        return stay.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StayBookingResponse>> GetForTrip(
        long userId, long tripId)
    {
        var tripStays = await stays.GetForTrip(userId, tripId);

        return tripStays.Select(stay => stay.ToResponse()).ToList();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<StayBookingResponse>> GetById(
        long userId, long tripId, long stayId)
    {
        var stay = await stays.GetById(userId, stayId);

        if (stay.TripId != tripId)
        {
            return ServiceResult<StayBookingResponse>.Failure(
                ServiceResult.NotFound("Stay not found."));
        }

        return stay.ToResponse();
    }

    /// <inheritdoc />
    public async Task<ServiceResult<StayBookingResponse>> Update(
        long userId, long tripId, long stayId, UpdateStayBookingRequest request)
    {
        var existingStay = await stays.GetById(userId, stayId);

        if (existingStay.TripId != tripId)
        {
            return ServiceResult<StayBookingResponse>.Failure(
                ServiceResult.NotFound("Stay not found."));
        }

        if (!CanEdit(existingStay, userId))
        {
            return ServiceResult<StayBookingResponse>.Failure(
                ServiceResult.Forbidden());
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Invalid("Name is required.");
        }

        if (request.CheckIn is not { } checkIn ||
            request.CheckOut is not { } checkOut)
        {
            return Invalid("Check-in and check-out are required.");
        }

        if (checkOut <= checkIn)
        {
            return Invalid("Checkout must be after checkin.");
        }

        if (request.Price is < 0)
        {
            return Invalid("Price cannot be negative.");
        }

        if (request.GuestIds is null || request.GuestIds.Count == 0)
        {
            return Invalid("Select at least one guest.");
        }

        var members = await trips.GetMembers(userId, tripId);
        var memberIds = members.Select(member => member.Id).ToHashSet();

        if (request.GuestIds.Any(guestId =>
                !memberIds.Contains(guestId)))
        {
            return Invalid("Guests must be members of the trip.");
        }

        var stay = await stays.Update(userId, new StayBookingUpdate(
            stayId,
            request.Name.Trim(),
            request.Address,
            checkIn,
            checkOut,
            request.Reference,
            request.Price,
            request.Comment,
            request.GuestIds.Distinct().ToList()));

        return stay.ToResponse();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> Delete(
        long userId, long tripId, long stayId)
    {
        var existingStay = await stays.GetById(userId, stayId);

        if (existingStay.TripId != tripId)
        {
            return ServiceResult.NotFound("Stay not found.");
        }

        if (!CanEdit(existingStay, userId))
        {
            return ServiceResult.Forbidden();
        }

        var files = await fileService.GetStoredFileNames(userId, stayId, AttachmentBookingType.Stay);

        await stays.Delete(userId, stayId);
        fileService.DeleteStoredFiles(files);

        return ServiceResult.Success();
    }

    private static ServiceResult<StayBookingResponse> Invalid(string error) =>
        ServiceResult<StayBookingResponse>.Failure(
            ServiceResult.Invalid(error));

    private static bool CanEdit(StayBooking stay, long userId) =>
        EditRules.CanEdit(userId, stay.CreatedBy.Id, stay.CreatedBy.IsDeleted);
}