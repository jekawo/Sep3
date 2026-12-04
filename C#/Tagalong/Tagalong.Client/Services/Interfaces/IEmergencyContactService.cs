using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services.Interfaces;

public interface IEmergencyContactService
{
    Task<TripEmergencyContactsResponse> GetByTripAsync(long tripId);
}