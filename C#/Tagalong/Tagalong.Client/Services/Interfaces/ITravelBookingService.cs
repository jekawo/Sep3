using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>Travel bookings.</summary>
public interface ITravelBookingService
{
    /// <summary>Lists a trip's travel bookings.</summary>
    Task<List<TravelBookingDto>> GetTravelBookingsAsync(int tripId);

    /// <summary>null when the booking doesn't exist in this trip.</summary>
    Task<TravelBookingDto?> GetTravelBookingAsync(int tripId, int bookingId);

    /// <summary>Adds a travel booking.</summary>
    Task<TravelBookingDto> CreateTravelBookingAsync(int tripId, CreateTravelBookingRequest request);

    /// <summary>Changes a travel booking.</summary>
    Task<TravelBookingDto> UpdateTravelBookingAsync(int tripId, int bookingId, UpdateTravelBookingRequest request);

    /// <summary>Deletes a travel booking.</summary>
    Task DeleteTravelBookingAsync(int tripId, int bookingId);
}
