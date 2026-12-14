package tagalong.dao;

import tagalong.grpc.EmergencyContact;

import java.util.List;

public record ParticipantEmergencyContacts(
    long userId,
    String username,
    List<EmergencyContact> contacts
) {

}
