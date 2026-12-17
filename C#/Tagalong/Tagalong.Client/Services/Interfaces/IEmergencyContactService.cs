using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>Emergency contacts.</summary>
public interface IEmergencyContactService
{
    /// <summary>The contacts of everyone on a trip.</summary>
    Task<TripEmergencyContactsResponse> GetByTripAsync(long tripId);

    /// <summary>Adds a contact for the user.</summary>
    Task<EmergencyContactDto> AddEmergencyContactAsync(AddEmergencyContactRequest request);

    /// <summary>The user's own contacts.</summary>
    Task<List<EmergencyContactDto>> GetMineAsync();

    /// <summary>Changes the contact with the given phone number.</summary>
    Task<EmergencyContactDto> UpdateEmergencyContactAsync(string currentPhone, UpdateEmergencyContactRequest request);

    /// <summary>Deletes the contact with the given phone number.</summary>
    Task DeleteEmergencyContactAsync(string phone);
}
