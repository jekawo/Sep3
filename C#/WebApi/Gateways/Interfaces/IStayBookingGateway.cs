using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to stay bookings in the data server.</summary>
public interface IStayBookingGateway
{
    /// <summary>Stores a new stay.</summary>
    Task<StayBooking> Create(long userId, StayBookingCreation stay);
    /// <summary>Lists a trip's stays.</summary>
    Task<IReadOnlyList<StayBooking>> GetForTrip(long userId, long tripId);
    /// <summary>Returns one stay.</summary>
    Task<StayBooking> GetById(long userId, long stayId);
    /// <summary>Saves changes to a stay.</summary>
    Task<StayBooking> Update(long userId, StayBookingUpdate stay);
    /// <summary>Deletes a stay.</summary>
    Task Delete(long userId, long stayId);
}