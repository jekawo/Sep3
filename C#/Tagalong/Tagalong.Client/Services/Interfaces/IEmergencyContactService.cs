using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Services.Interfaces;

public interface IEmergencyContactService
{
    Task<EmergencyContactDto> AddEmergencyContactAsync(AddEmergencyContactRequest request);
}