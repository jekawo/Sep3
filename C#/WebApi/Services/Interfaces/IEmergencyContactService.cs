using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace WebApi.Services.Interfaces;

public interface IEmergencyContactService
{
    Task<EmergencyContactDto> Add(long userId, AddEmergencyContactRequest request);
}