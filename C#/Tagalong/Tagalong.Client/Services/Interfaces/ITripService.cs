using Tagalong.Contracts.DTOs;
namespace Tagalong.Client.Services.Interfaces;

/// <summary>The user's trips.</summary>
public interface ITripService
{
    /// <summary>
    /// The logged-in user's trips. May come from a short-lived cache; pass refresh: true
    /// where the list must be up to date, such as the My trips page.
    /// </summary>
    Task<List<TripDto>> GetMyTripsAsync(bool refresh = false);
    /// <summary>Creates a trip.</summary>
    Task<TripDto> CreateTripAsync(TripRequest request);
    /// <summary>Changes a trip.</summary>
    Task<TripDto> UpdateTripAsync(int tripId, TripRequest request);
    /// <summary>Only the organizer may delete a trip.</summary>
    Task DeleteTripAsync(int tripId);
}
