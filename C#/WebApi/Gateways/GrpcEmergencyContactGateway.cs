using WebApi.Gateways.Interfaces;
using WebApi.Models;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Emergency contacts, stored by the data server.</summary>
public class GrpcEmergencyContactGateway( 
    Proto.EmergencyContactService.EmergencyContactServiceClient client) : IEmergencyContactGateway
{
    /// <inheritdoc />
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

    /// <inheritdoc />
    public async Task<EmergencyContact> Update(
        long userId, string currentPhone, string name, string phone, string? relation)
    {
        var response = await client.UpdateEmergencyContactAsync(new Proto.UpdateEmergencyContactRequest
        {
            RequestingUserId = userId,
            CurrentPhone = currentPhone,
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

    /// <inheritdoc />
    public async Task Delete(long userId, string phone)
    {
        await client.DeleteEmergencyContactAsync(new Proto.DeleteEmergencyContactRequest
        {
            RequestingUserId = userId,
            Phone = phone
        });
    }

    /// <inheritdoc />
    public async Task<List<ParticipantEmergencyContacts>> GetByTrip(
        long tripId, long requestingUserId)
    {
        var response = await client.GetTripEmergencyContactsAsync(
            new Proto.GetTripEmergencyContactsRequest
            {
                TripId = tripId,
                RequestingUserId = requestingUserId
            });

        return response.Participants
            .Select(participant => new ParticipantEmergencyContacts(
                participant.UserId,
                participant.Username,
                participant.Contacts
                    .Select(contact => new EmergencyContact(
                        contact.UserId,
                        contact.Name,
                        contact.Phone,
                        string.IsNullOrEmpty(contact.Relation)
                            ? null
                            : contact.Relation))
                    .ToList()))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<List<EmergencyContact>> GetByUser(long userId)
    {
        var response = await client.GetMyEmergencyContactsAsync(
            new Proto.GetMyEmergencyContactsRequest
            {
                RequestingUserId = userId
            });

        return response.Contacts
            .Select(contact => new EmergencyContact(
                contact.UserId,
                contact.Name,
                contact.Phone,
                string.IsNullOrEmpty(contact.Relation)
                    ? null
                    : contact.Relation))
            .ToList();
    }
}