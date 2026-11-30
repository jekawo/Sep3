using Tagalong.Contracts.DTOs;
namespace Tagalong.Client.Services.Interfaces;

public interface ITripService
{
    Task<List<TripDto>> GetMyTripsAsync();
    Task<TripDto> CreateTripAsync(TripRequest request);
    Task<TripDto> UpdateTripAsync(int tripId, TripRequest request);
}
