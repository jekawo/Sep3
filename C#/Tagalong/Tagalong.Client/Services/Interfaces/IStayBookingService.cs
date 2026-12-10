using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services.Interfaces;

public interface IStayBookingService
{
    Task<List<StayBookingDto>> GetStayBookingsAsync(int tripId);

    Task<StayBookingDto?> GetStayBookingAsync(int tripId, int bookingId);

    Task<StayBookingDto> CreateStayBookingAsync(int tripId, CreateStayBookingRequest request);

    Task<StayBookingDto> UpdateStayBookingAsync(int tripId, int bookingId, UpdateStayBookingRequest request);

    Task DeleteStayBookingAsync(int tripId, int bookingId);
}

