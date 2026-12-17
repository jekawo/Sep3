using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>Accommodation bookings.</summary>
public interface IStayBookingService
{
    /// <summary>Adds a stay to a trip.</summary>
    Task<ServiceResult<StayBookingResponse>> Add(
        long userId, long tripId, CreateStayBookingRequest request);

    Task<IReadOnlyList<StayBookingResponse>> GetForTrip(
        long userId, long tripId);

    Task<ServiceResult<StayBookingResponse>> GetById(
        long userId, long tripId, long stayId);

    Task<ServiceResult<StayBookingResponse>> Update(
        long userId, long tripId, long stayId, UpdateStayBookingRequest request);

    Task<ServiceResult> Delete(
        long userId, long tripId, long stayId);
}

