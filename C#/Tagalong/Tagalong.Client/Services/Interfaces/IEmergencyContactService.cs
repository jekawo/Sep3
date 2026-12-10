using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services.Interfaces;

public interface IEmergencyContactService
{
    Task<TripEmergencyContactsResponse> GetByTripAsync(long tripId);

    Task<EmergencyContactDto> AddEmergencyContactAsync(AddEmergencyContactRequest request);

    Task<List<EmergencyContactDto>> GetMineAsync();

    Task<EmergencyContactDto> UpdateEmergencyContactAsync(string currentPhone, UpdateEmergencyContactRequest request);

    Task DeleteEmergencyContactAsync(string phone);
}
