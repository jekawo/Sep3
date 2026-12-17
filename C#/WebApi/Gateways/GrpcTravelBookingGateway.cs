using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Travel bookings, stored by the data server.</summary>
public class GrpcTravelBookingGateway(
    Proto.TravelBookingService.TravelBookingServiceClient client) : ITravelBookingGateway
{
    /// <inheritdoc />
    public async Task<TripTravelBooking> Create(long userId, long tripId, TravelBookingDetails details) =>
        (await client.CreateTravelBookingAsync(details.ToCreateProto(userId, tripId))).ToModel();

    /// <inheritdoc />
    public async Task<IReadOnlyList<TripTravelBooking>> GetForTrip(long userId, long tripId)
    {
        var response = await client.ListTravelBookingsAsync(
            new Proto.ListTravelBookingsRequest { RequestingUserId = userId, TripId = tripId });

        return response.TravelBookings.Select(booking => booking.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<TripTravelBooking> GetById(long userId, long bookingId)
    {
        var response = await client.GetTravelBookingAsync(
            new Proto.GetTravelBookingRequest { RequestingUserId = userId, BookingId = bookingId });

        return response.ToModel();
    }

    /// <inheritdoc />
    public async Task<TripTravelBooking> Update(long userId, long bookingId, TravelBookingDetails details) =>
        (await client.UpdateTravelBookingAsync(details.ToUpdateProto(userId, bookingId))).ToModel();

    /// <inheritdoc />
    public async Task Delete(long userId, long bookingId) =>
        await client.DeleteTravelBookingAsync(
            new Proto.DeleteTravelBookingRequest { RequestingUserId = userId, BookingId = bookingId });
}
