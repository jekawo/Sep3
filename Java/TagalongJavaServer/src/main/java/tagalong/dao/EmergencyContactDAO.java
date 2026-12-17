package tagalong.dao;

import tagalong.grpc.EmergencyContact;
import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

/** Storage of emergency contacts. */
public interface EmergencyContactDAO {
    /** Adds a contact for a user. */
    EmergencyContact create (
        long userid,
        String name,
        String phone,
        String relation
    ) throws SQLException;

    /** The contacts of every member of a trip. */
    List<ParticipantEmergencyContacts> findByTrip(
        long tripId,
        long requestingUserId
    ) throws SQLException;

    /** A user's own contacts. */
    List<EmergencyContact> findByUser(long userId) throws SQLException;

    /** Empty when the user has no contact with currentPhone. */
    Optional<EmergencyContact> update(
        long userId,
        String currentPhone,
        String name,
        String phone,
        String relation
    ) throws SQLException;

    /** false when the user has no contact with that phone. */
    boolean delete(long userId, String phone) throws SQLException;
}
