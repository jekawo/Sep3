package tagalong.dao;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.ArrayList;
import java.util.List;

// The files of booking attachments live outside the database, so when trips are deleted the caller
// needs their names to remove them too. Read them before the delete, in the same transaction.
final class StoredFiles {
    private StoredFiles() {
    }

    // tripIdsQuery selects trip ids and takes the longs as its parameters, for example "SELECT ? ".
    static List<String> inTrips(Connection connection, String tripIdsQuery, long... parameters)
            throws SQLException {
        String sql = "SELECT a.stored_file_name FROM booking_attachments a "
                + "LEFT JOIN stay_bookings s ON s.id = a.stay_booking_id "
                + "LEFT JOIN travel_bookings t ON t.id = a.travel_booking_id "
                + "WHERE COALESCE(s.trip_id, t.trip_id) IN (" + tripIdsQuery + ")";
        List<String> names = new ArrayList<>();

        try (PreparedStatement statement = connection.prepareStatement(sql)) {
            for (int i = 0; i < parameters.length; i++) {
                statement.setLong(i + 1, parameters[i]);
            }

            try (ResultSet rs = statement.executeQuery()) {
                while (rs.next()) {
                    names.add(rs.getString("stored_file_name"));
                }
            }
        }

        return names;
    }
}
