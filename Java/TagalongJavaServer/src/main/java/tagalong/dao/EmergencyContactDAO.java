package tagalong.dao;

import tagalong.grpc.EmergencyContact;
import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface EmergencyContactDAO {
    EmergencyContact create (
        long userid,
        String name,
        String phone,
        String relation
    ) throws SQLException;

    List<ParticipantEmergencyContacts> findByTrip(
        long tripId,
        long requestingUserId
    ) throws SQLException;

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
