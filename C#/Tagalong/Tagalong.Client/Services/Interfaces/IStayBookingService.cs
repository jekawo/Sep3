using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>Accommodation bookings.</summary>
public interface IStayBookingService
{
    /// <summary>Lists a trip's stays.</summary>
    Task<List<StayBookingDto>> GetStayBookingsAsync(int tripId);

    /// <summary>Returns one stay, or null.</summary>
    Task<StayBookingDto?> GetStayBookingAsync(int tripId, int bookingId);

    /// <summary>Adds a stay.</summary>
    Task<StayBookingDto> CreateStayBookingAsync(int tripId, CreateStayBookingRequest request);

    /// <summary>Changes a stay.</summary>
    Task<StayBookingDto> UpdateStayBookingAsync(int tripId, int bookingId, UpdateStayBookingRequest request);

    /// <summary>Deletes a stay.</summary>
    Task DeleteStayBookingAsync(int tripId, int bookingId);
}

