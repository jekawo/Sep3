using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services.Interfaces;

public interface ITravelBookingService
{
    Task<List<TravelBookingDto>> GetTravelBookingsAsync(int tripId);

    /// <summary>null when the booking doesn't exist in this trip.</summary>
    Task<TravelBookingDto?> GetTravelBookingAsync(int tripId, int bookingId);

    Task<TravelBookingDto> CreateTravelBookingAsync(int tripId, CreateTravelBookingRequest request);

    Task<TravelBookingDto> UpdateTravelBookingAsync(int tripId, int bookingId, UpdateTravelBookingRequest request);

    Task DeleteTravelBookingAsync(int tripId, int bookingId);
}
