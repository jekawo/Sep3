using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

public interface IStayBookingGateway
{
    Task<StayBooking> Create(long userId, StayBookingCreation stay);
    Task<IReadOnlyList<StayBooking>> GetForTrip(long userId, long tripId);
    Task<StayBooking> GetById(long userId, long stayId);
    Task<StayBooking> Update(long userId, StayBookingUpdate stay);
    Task Delete(long userId, long stayId);
}