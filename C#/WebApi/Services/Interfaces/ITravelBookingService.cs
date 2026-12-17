using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace WebApi.Services.Interfaces;

/// <summary>Travel bookings.</summary>
public interface ITravelBookingService
{
    /// <summary>Adds a travel booking to a trip.</summary>
    /// <summary>
    /// <summary>Lists a trip's travel bookings.</summary>
    /// The request must already be validated. Fails as Invalid when a traveller is not on the trip.
    /// </summary>
    Task<ServiceResult<TravelBookingDto>> Add(long userId, long tripId, CreateTravelBookingRequest request);

    /// <summary>Sorted by date, then departure time.</summary>
    Task<IReadOnlyList<TravelBookingDto>> GetForTrip(long userId, long tripId);

    /// <summary>Fails as NotFound when the booking belongs to another trip.</summary>
    Task<ServiceResult<TravelBookingDto>> GetById(long userId, long tripId, long bookingId);

    /// <summary>Fails as Forbidden when the user did not create the booking.</summary>
    Task<ServiceResult<TravelBookingDto>> Update(
        long userId, long tripId, long bookingId, UpdateTravelBookingRequest request);

    /// <summary>Fails as Forbidden when the user did not create the booking.</summary>
    Task<ServiceResult> Delete(long userId, long tripId, long bookingId);
}
