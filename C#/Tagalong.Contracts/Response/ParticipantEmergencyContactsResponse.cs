using Tagalong.Contracts.DTOs;

namespace Tagalong.Contracts.Response;

/// <summary>The emergency contacts of one trip member.</summary>
public record ParticipantEmergencyContactsResponse(
    long UserId,
    string Username,
    List<EmergencyContactDto> Contacts
);