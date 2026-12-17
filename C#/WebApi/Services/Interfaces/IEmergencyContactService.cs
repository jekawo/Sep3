using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>Emergency contacts.</summary>
public interface IEmergencyContactService
{
    /// <summary>Adds a contact for the user.</summary>
    Task<EmergencyContactDto> Add(
        long userId,
        AddEmergencyContactRequest request);

    Task<TripEmergencyContactsResponse> GetByTrip(
        long tripId,
        long requestingUserId);

    /// <summary>Lists the user's own contacts.</summary>
    Task<List<EmergencyContactDto>> GetMine(long userId);

    /// <summary>Changes the user's contact with the given phone number.</summary>
    Task<EmergencyContactDto> Update(
        long userId,
        string currentPhone,
        UpdateEmergencyContactRequest request);

    /// <summary>Removes the user's contact with the given phone number.</summary>
    Task Delete(long userId, string phone);
}