package tagalong.dao;

import tagalong.grpc.Activity;
import tagalong.grpc.CreateActivityRequest;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface ActivityDAO
{
    // The request must already be validated, including the date and time formats.
    Activity create(CreateActivityRequest request) throws SQLException;

    Optional<Activity> findById(long activityId) throws SQLException;

    List<Activity> findByTrip(long tripId) throws SQLException;

    Activity update(Activity activity) throws SQLException;

    // Its votes are removed too (ON DELETE CASCADE). False when no activity had that id.
    boolean delete(long activityId) throws SQLException;
}
