package tagalong.dao;

import tagalong.grpc.EmergencyContact;

import java.util.List;

/** A trip member together with their emergency contacts. */
public record ParticipantEmergencyContacts(
    long userId,
    String username,
    List<EmergencyContact> contacts
) {

}
