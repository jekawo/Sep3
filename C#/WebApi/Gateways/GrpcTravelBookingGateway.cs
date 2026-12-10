using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcTravelBookingGateway(
    Proto.TravelBookingService.TravelBookingServiceClient client) : ITravelBookingGateway
{
    public async Task<TripTravelBooking> Create(long userId, long tripId, TravelBookingDetails details) =>
        (await client.CreateTravelBookingAsync(details.ToCreateProto(userId, tripId))).ToModel();

    public async Task<IReadOnlyList<TripTravelBooking>> GetForTrip(long userId, long tripId)
    {
        var response = await client.ListTravelBookingsAsync(
            new Proto.ListTravelBookingsRequest { RequestingUserId = userId, TripId = tripId });

        return response.TravelBookings.Select(booking => booking.ToModel()).ToList();
    }

    public async Task<TripTravelBooking> GetById(long userId, long bookingId)
    {
        var response = await client.GetTravelBookingAsync(
            new Proto.GetTravelBookingRequest { RequestingUserId = userId, BookingId = bookingId });

        return response.ToModel();
    }

    public async Task<TripTravelBooking> Update(long userId, long bookingId, TravelBookingDetails details) =>
        (await client.UpdateTravelBookingAsync(details.ToUpdateProto(userId, bookingId))).ToModel();

    public async Task Delete(long userId, long bookingId) =>
        await client.DeleteTravelBookingAsync(
            new Proto.DeleteTravelBookingRequest { RequestingUserId = userId, BookingId = bookingId });
}
