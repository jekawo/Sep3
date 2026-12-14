namespace WebApi.Models;

public record ParticipantEmergencyContacts(
    long UserId,
    string Username,
    List<EmergencyContact> Contacts
);