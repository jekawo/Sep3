package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.database.Timestamps;
import tagalong.grpc.Notification;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Statement;
import java.util.ArrayList;
import java.util.List;

/** PostgreSQL implementation of NotificationDAO. */
public class NotificationDAOImpl implements NotificationDAO
{
    private static final String COLUMNS =
        "id, user_id, type, title, message, trip_id, created_at, read_at, actor_id, reference_id";

    // Names, trip details and the invite's state are read when listing, so they are never out of date.
    private static final String LIST_SQL = """
            SELECT n.id, n.user_id, n.type, n.title, n.message, n.trip_id, n.created_at, n.read_at,
                   n.actor_id, n.reference_id,
                   COALESCE(a.name, a.username) AS actor_name,
                   t.title AS trip_title, t.start_date, t.end_date,
                   CASE WHEN di.id IS NULL THEN NULL
                        WHEN di.status = 'PENDING' AND di.expires_at <= now() THEN 'EXPIRED'
                        ELSE di.status END AS invite_status
            FROM notifications n
            LEFT JOIN users a ON a.id = n.actor_id
            LEFT JOIN trips t ON t.id = n.trip_id
            LEFT JOIN trip_direct_invites di
                   ON n.type = 'InviteReceived' AND di.id = n.reference_id
            WHERE n.user_id = ?
            """;

    @Override
    public List<Notification> createForUsers(
        List<Long> userIds, String type, String title, String message, long tripId,
        long actorId, long referenceId, boolean markRead)
            throws SQLException
    {
        String deleteSql = "DELETE FROM notifications WHERE user_id = ? AND type = ? AND reference_id = ?";
        String sql = "INSERT INTO notifications (user_id, type, title, message, trip_id, actor_id, reference_id, read_at) " +
            "VALUES (?, ?, ?, ?, ?, ?, ?, CASE WHEN ? THEN now() END) RETURNING " + COLUMNS;

        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);

            try (PreparedStatement statement = connection.prepareStatement(sql);
                 PreparedStatement delete = connection.prepareStatement(deleteSql))
            {
                List<Notification> created = new ArrayList<>();

                for (long userId : userIds)
                {
                    if (referenceId > 0)
                    {
                        // Sending the same invite again replaces its notification instead of adding another.
                        delete.setLong(1, userId);
                        delete.setString(2, type);
                        delete.setLong(3, referenceId);
                        delete.executeUpdate();
                    }

                    statement.setLong(1, userId);
                    statement.setString(2, type);
                    statement.setString(3, title);
                    statement.setString(4, message.isEmpty() ? null : message);

                    if (tripId > 0)
                    {
                        statement.setLong(5, tripId);
                    }
                    else
                    {
                        statement.setNull(5, java.sql.Types.BIGINT);
                    }

                    setNullable(statement, 6, actorId);
                    setNullable(statement, 7, referenceId);
                    statement.setBoolean(8, markRead);

                    try (ResultSet rs = statement.executeQuery())
                    {
                        rs.next();
                        created.add(map(rs, false));
                    }
                }

                connection.commit();

                return created;
            }
            catch (SQLException e)
            {
                connection.rollback();
                throw e;
            }
        }
    }

    @Override
    public List<Notification> findByUser(long userId, boolean unreadOnly, String type, int limit)
        throws SQLException
    {
        boolean byType = !type.isEmpty();
        String sql = LIST_SQL +
            (unreadOnly ? " AND n.read_at IS NULL" : "") +
            (byType ? " AND n.type = ?" : "") +
            " ORDER BY n.created_at DESC, n.id DESC LIMIT ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            int next = 1;
            statement.setLong(next++, userId);

            if (byType)
            {
                statement.setString(next++, type);
            }

            statement.setInt(next, limit);

            try (ResultSet rs = statement.executeQuery())
            {
                List<Notification> notifications = new ArrayList<>();

                while (rs.next())
                {
                    notifications.add(map(rs, true));
                }

                return notifications;
            }
        }
    }

    @Override
    public long countUnread(long userId) throws SQLException
    {
        String sql = "SELECT count(*) FROM notifications WHERE user_id = ? AND read_at IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                rs.next();

                return rs.getLong(1);
            }
        }
    }

    @Override
    public boolean markRead(long userId, long notificationId) throws SQLException
    {
        // Marking an already read notification again is fine and keeps the first read time.
        String sql = "UPDATE notifications SET read_at = COALESCE(read_at, now()) " +
            "WHERE id = ? AND user_id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, notificationId);
            statement.setLong(2, userId);

            return statement.executeUpdate() > 0;
        }
    }

    @Override
    public long markAllRead(long userId) throws SQLException
    {
        String sql = "UPDATE notifications SET read_at = now() WHERE user_id = ? AND read_at IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);

            return statement.executeUpdate();
        }
    }

    @Override
    public long markReadMatching(long userId, String type, long referenceId, long tripId)
        throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection())
        {
            long wantedTrip = tripId;

            if (wantedTrip <= 0 && referenceId > 0)
            {
                // Handling one invite to a trip handles every invite to it, so the trip is looked up.
                try (PreparedStatement lookup = connection.prepareStatement(
                    "SELECT trip_id FROM notifications WHERE user_id = ? AND type = ? AND reference_id = ?"))
                {
                    lookup.setLong(1, userId);
                    lookup.setString(2, type);
                    lookup.setLong(3, referenceId);

                    try (ResultSet rs = lookup.executeQuery())
                    {
                        if (rs.next())
                        {
                            wantedTrip = rs.getLong(1);
                        }
                    }
                }
            }

            String sql = "UPDATE notifications SET read_at = now() " +
                "WHERE user_id = ? AND type = ? AND read_at IS NULL " +
                "AND ((? > 0 AND reference_id = ?) OR (? > 0 AND trip_id = ?))";

            try (PreparedStatement statement = connection.prepareStatement(sql))
            {
                statement.setLong(1, userId);
                statement.setString(2, type);
                statement.setLong(3, referenceId);
                statement.setLong(4, referenceId);
                statement.setLong(5, wantedTrip);
                statement.setLong(6, wantedTrip);

                return statement.executeUpdate();
            }
        }
    }

    /** Binds a number, or NULL when it is zero. */
    private static void setNullable(PreparedStatement statement, int index, long value) throws SQLException
    {
        if (value > 0)
        {
            statement.setLong(index, value);
        }
        else
        {
            statement.setNull(index, java.sql.Types.BIGINT);
        }
    }

    // joined is true for the list query, which also has the names, trip details and invite state.
    private static Notification map(ResultSet rs, boolean joined) throws SQLException
    {
        String message = rs.getString("message");
        long tripId = rs.getLong("trip_id");
        // wasNull refers to the column read last, so it is asked for right away.
        boolean noTrip = rs.wasNull();
        var readAt = rs.getTimestamp("read_at");

        Notification.Builder builder = Notification.newBuilder()
            .setId(rs.getLong("id"))
            .setUserId(rs.getLong("user_id"))
            .setType(rs.getString("type"))
            .setTitle(rs.getString("title"))
            .setMessage(message == null ? "" : message)
            .setTripId(noTrip ? 0 : tripId)
            .setCreatedAt(Timestamps.toProto(rs.getTimestamp("created_at").toInstant()));

        if (readAt != null)
        {
            builder.setReadAt(Timestamps.toProto(readAt.toInstant()));
        }

        long actorId = rs.getLong("actor_id");
        builder.setActorId(rs.wasNull() ? 0 : actorId);
        long referenceId = rs.getLong("reference_id");
        builder.setReferenceId(rs.wasNull() ? 0 : referenceId);

        if (joined)
        {
            builder.setActorName(orEmpty(rs.getString("actor_name")))
                .setTripTitle(orEmpty(rs.getString("trip_title")))
                .setTripStartDate(orEmpty(rs.getString("start_date")))
                .setTripEndDate(orEmpty(rs.getString("end_date")))
                .setInviteStatus(orEmpty(rs.getString("invite_status")));
        }

        return builder.build();
    }

    /** Protobuf strings cannot be null, so missing values become empty strings. */
    private static String orEmpty(String value)
    {
        return value == null ? "" : value;
    }
}
