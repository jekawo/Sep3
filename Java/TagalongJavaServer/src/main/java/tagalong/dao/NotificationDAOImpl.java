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

public class NotificationDAOImpl implements NotificationDAO
{
    private static final String COLUMNS =
        "id, user_id, type, title, message, trip_id, created_at, read_at";

    @Override
    public List<Notification> createForUsers(
        List<Long> userIds, String type, String title, String message, long tripId)
            throws SQLException
    {
        String sql = "INSERT INTO notifications (user_id, type, title, message, trip_id) " +
            "VALUES (?, ?, ?, ?, ?) RETURNING " + COLUMNS;

        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);

            try (PreparedStatement statement = connection.prepareStatement(sql))
            {
                List<Notification> created = new ArrayList<>();

                for (long userId : userIds)
                {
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

                    try (ResultSet rs = statement.executeQuery())
                    {
                        rs.next();
                        created.add(map(rs));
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
    public List<Notification> findByUser(long userId, boolean unreadOnly, int limit)
        throws SQLException
    {
        String sql = "SELECT " + COLUMNS + " FROM notifications WHERE user_id = ?" +
            (unreadOnly ? " AND read_at IS NULL" : "") +
            " ORDER BY created_at DESC, id DESC LIMIT ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);
            statement.setInt(2, limit);

            try (ResultSet rs = statement.executeQuery())
            {
                List<Notification> notifications = new ArrayList<>();

                while (rs.next())
                {
                    notifications.add(map(rs));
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

    private static Notification map(ResultSet rs) throws SQLException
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

        return builder.build();
    }
}
