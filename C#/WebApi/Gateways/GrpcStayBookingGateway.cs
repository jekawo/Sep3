using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Stay bookings, stored by the data server.</summary>
public class GrpcStayBookingGateway(
    Proto.StayBookingService.StayBookingServiceClient client)
    : IStayBookingGateway
{
    /// <inheritdoc />
    public async Task<StayBooking> Create(long userId,
        StayBookingCreation stay)
    {
        var created = await client.CreateStayBookingAsync(stay.ToProto(userId));

        return created.ToModel();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StayBooking>> GetForTrip(
        long userId, long tripId)
    {
        var response = await client.ListStayBookingsAsync(
            new Proto.ListStayBookingsRequest
            {
                RequestingUserId = userId,
                TripId = tripId
            });

        return response.StayBookings.Select(stay => stay.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<StayBooking> GetById(long userId, long stayId)
    {
        var request = new Proto.GetStayBookingRequest
        {
            RequestingUserId = userId,
            BookingId = stayId
        };

        var response = await client.GetStayBookingAsync(request);
        return response.ToModel();
    }

    /// <inheritdoc />
    public async Task<StayBooking> Update(long userId,
        StayBookingUpdate stay)
    {
        var request = stay.ToProto(userId);
        var response = await client.UpdateStayBookingAsync(request);
        return response.ToModel();
    }

    /// <inheritdoc />
    public async Task Delete(long userId, long stayId)
    {
        var request = new Proto.DeleteStayBookingRequest
        {
            RequestingUserId = userId,
            BookingId = stayId
        };

        await client.DeleteStayBookingAsync(request);
    }
}