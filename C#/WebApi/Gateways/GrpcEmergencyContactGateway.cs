using WebApi.Gateways.Interfaces;
using WebApi.Models;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcEmergencyContactGateway( 
    Proto.EmergencyContactService.EmergencyContactServiceClient client) : IEmergencyContactGateway
{
    public async Task<EmergencyContact> Add(long userId, string name, string phone, string? relation)
    {
        var response = await client.AddEmergencyContactAsync(new Proto.AddEmergencyContactRequest
        {
            RequestingUserId = userId,
            Name = name,
            Phone = phone,
            Relation = relation ?? string.Empty
        });

        return new EmergencyContact(
            response.UserId,
            response.Name,
            response.Phone,
            string.IsNullOrEmpty(response.Relation) ? null : response.Relation);
    }
}