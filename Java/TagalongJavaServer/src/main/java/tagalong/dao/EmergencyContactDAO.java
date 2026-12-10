package tagalong.dao;

import tagalong.grpc.EmergencyContact;
import java.sql.SQLException;
import java.util.List;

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
}
