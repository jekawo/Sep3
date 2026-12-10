using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

public interface IEmergencyContactService
{
    Task<EmergencyContactDto> Add(
        long userId,
        AddEmergencyContactRequest request);

    Task<TripEmergencyContactsResponse> GetByTrip(
        long tripId,
        long requestingUserId);

    Task<List<EmergencyContactDto>> GetMine(long userId);

    Task<EmergencyContactDto> Update(
        long userId,
        string currentPhone,
        UpdateEmergencyContactRequest request);

    Task Delete(long userId, string phone);
}