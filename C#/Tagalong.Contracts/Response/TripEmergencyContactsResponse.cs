namespace Tagalong.Contracts.Response;

/// <summary>The emergency contacts of everyone on a trip.</summary>
public record TripEmergencyContactsResponse(
    long TripId,
    List<ParticipantEmergencyContactsResponse> Participants
);