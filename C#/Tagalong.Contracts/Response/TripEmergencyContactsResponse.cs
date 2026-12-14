namespace Tagalong.Contracts.Response;

public record TripEmergencyContactsResponse(
    long TripId,
    List<ParticipantEmergencyContactsResponse> Participants
);