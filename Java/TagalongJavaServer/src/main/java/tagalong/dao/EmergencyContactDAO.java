package tagalong.dao;

import tagalong.grpc.EmergencyContact;
import java.sql.SQLException;

public interface EmergencyContactDAO {
    EmergencyContact create (long userid, String name, String phone, String relation) throws SQLException;
}
