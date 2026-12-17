namespace WebApi.Models;

/// <summary>The emergency contacts of one trip member.</summary>
public record ParticipantEmergencyContacts(
    long UserId,
    string Username,
    List<EmergencyContact> Contacts
);