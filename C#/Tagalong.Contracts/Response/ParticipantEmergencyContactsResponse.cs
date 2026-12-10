using Tagalong.Contracts.DTOs;

namespace Tagalong.Contracts.Response;

public record ParticipantEmergencyContactsResponse(
    long UserId,
    string Username,
    List<EmergencyContactDto> Contacts
);