using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to travel bookings in the data server.</summary>
public interface ITravelBookingGateway
{
    /// <summary>Stores a new travel booking.</summary>
    Task<TripTravelBooking> Create(long userId, long tripId, TravelBookingDetails details);

    /// <summary>Sorted by date, then departure time.</summary>
    Task<IReadOnlyList<TripTravelBooking>> GetForTrip(long userId, long tripId);

    /// <summary>Returns one travel booking.</summary>
    Task<TripTravelBooking> GetById(long userId, long bookingId);

    /// <summary>Saves changes to a travel booking.</summary>
    Task<TripTravelBooking> Update(long userId, long bookingId, TravelBookingDetails details);

    /// <summary>Deletes a travel booking.</summary>
    Task Delete(long userId, long bookingId);
}
