using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using WebApi.Gateways.Interfaces;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

public class EmergencyContactService(
    IEmergencyContactGateway gateway) : IEmergencyContactService
{
    public async Task<EmergencyContactDto> Add(long userId, AddEmergencyContactRequest request)
    {
        var contact = await gateway.Add(
            userId,
            request.Name.Trim(),
            request.Phone.Replace(" ", " "),
            string.IsNullOrWhiteSpace(request.Relation)
                ? null
                : request.Relation.Trim());

        return new EmergencyContactDto(
            contact.Name,
            contact.Phone,
            contact.Relation);
    }
}