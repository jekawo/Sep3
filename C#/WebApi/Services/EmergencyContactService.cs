using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Gateways.Interfaces;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Emergency contacts of users and of the members of a trip.</summary>
public class EmergencyContactService(
    IEmergencyContactGateway gateway) : IEmergencyContactService
{
    /// <inheritdoc />
    public async Task<EmergencyContactDto> Add(
        long userId, AddEmergencyContactRequest request)
    {
        var contact = await gateway.Add(
            userId,
            request.Name.Trim(),
            request.Phone,
            string.IsNullOrWhiteSpace(request.Relation)
                ? null
                : request.Relation.Trim());

        return new EmergencyContactDto(
            contact.Name,
            contact.Phone,
            contact.Relation);
    }

    /// <inheritdoc />
    public async Task<EmergencyContactDto> Update(
        long userId, string currentPhone, UpdateEmergencyContactRequest request)
    {
        var contact = await gateway.Update(
            userId,
            currentPhone,
            request.Name.Trim(),
            request.Phone,
            string.IsNullOrWhiteSpace(request.Relation)
                ? null
                : request.Relation.Trim());

        return new EmergencyContactDto(
            contact.Name,
            contact.Phone,
            contact.Relation);
    }

    /// <inheritdoc />
    public Task Delete(long userId, string phone) =>
        gateway.Delete(userId, phone);

    /// <inheritdoc />
    public async Task<TripEmergencyContactsResponse> GetByTrip(
        long tripId, long requestingUserId)
    {
        var participants = await gateway.GetByTrip(
            tripId, requestingUserId);

        return new TripEmergencyContactsResponse(
            tripId,
            participants
                .Select(participant =>
                    new ParticipantEmergencyContactsResponse(
                        participant.UserId,
                        participant.Username,
                        participant.Contacts
                            .Select(contact => new EmergencyContactDto(
                                contact.Name,
                                contact.Phone,
                                contact.Relation))
                            .ToList()))
                .ToList());
    }

    /// <inheritdoc />
    public async Task<List<EmergencyContactDto>> GetMine(long userId)
    {
        var contacts = await gateway.GetByUser(userId);

        return contacts
            .Select(contact => new EmergencyContactDto(
                contact.Name,
                contact.Phone,
                contact.Relation))
            .ToList();
    }
}