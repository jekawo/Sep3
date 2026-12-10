using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

public interface ITravelBookingGateway
{
    Task<TripTravelBooking> Create(long userId, long tripId, TravelBookingDetails details);

    /// <summary>Sorted by date, then departure time.</summary>
    Task<IReadOnlyList<TripTravelBooking>> GetForTrip(long userId, long tripId);

    Task<TripTravelBooking> GetById(long userId, long bookingId);

    Task<TripTravelBooking> Update(long userId, long bookingId, TravelBookingDetails details);

    Task Delete(long userId, long bookingId);
}
