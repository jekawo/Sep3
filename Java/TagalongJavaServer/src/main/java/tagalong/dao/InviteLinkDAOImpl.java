package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.database.Timestamps;
import tagalong.grpc.InviteLink;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

/** PostgreSQL implementation of InviteLinkDAO. */
public class InviteLinkDAOImpl implements InviteLinkDAO
{
    @Override
    public InviteLink create(long tripId, long createdBy, String token, Instant expiresAt,
                             String wrappedTripKey) throws SQLException
    {
        String sql = "INSERT INTO trip_invite_links (trip_id, token, expires_at, created_by, wrapped_trip_key) "
                + "VALUES (?, ?, ?, ?, ?) RETURNING id";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, tripId);
            statement.setString(2, token);
            statement.setTimestamp(3, java.sql.Timestamp.from(expiresAt));
            statement.setLong(4, createdBy);
            statement.setString(5, wrappedTripKey);

            try (ResultSet rs = statement.executeQuery())
            {
                rs.next();
                return InviteLink.newBuilder()
                        .setId(rs.getLong("id"))
                        .setTripId(tripId)
                        .setToken(token)
                        .setExpiresAt(Timestamps.toProto(expiresAt))
                        .setWrappedTripKey(wrappedTripKey)
                        .build();
            }
        }
    }

    @Override
    public Optional<InviteLink> findByToken(String token) throws SQLException
    {
        String sql = "SELECT id, trip_id, token, expires_at, COALESCE(wrapped_trip_key, '') AS wrapped_trip_key "
                + "FROM trip_invite_links WHERE token = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, token);

            try (ResultSet rs = statement.executeQuery())
            {
                if (rs.next())
                {
                    return Optional.of(InviteLink.newBuilder()
                            .setId(rs.getLong("id"))
                            .setTripId(rs.getLong("trip_id"))
                            .setToken(rs.getString("token"))
                            .setExpiresAt(Timestamps.toProto(rs.getTimestamp("expires_at").toInstant()))
                            .setWrappedTripKey(rs.getString("wrapped_trip_key"))
                            .build());
                }
                return Optional.empty();
            }
        }
    }

    @Override
    public void join(long tripId, long userId, String wrappedTripKey) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);
            try
            {
                try (PreparedStatement statement = connection.prepareStatement(
                        "INSERT INTO trip_members (trip_id, user_id) VALUES (?, ?) ON CONFLICT DO NOTHING"))
                {
                    statement.setLong(1, tripId);
                    statement.setLong(2, userId);
                    statement.executeUpdate();
                }

                if (!wrappedTripKey.isEmpty())
                {
                    try (PreparedStatement statement = connection.prepareStatement(KeyDAOImpl.UPSERT))
                    {
                        statement.setLong(1, tripId);
                        statement.setLong(2, userId);
                        statement.setString(3, wrappedTripKey);
                        statement.setBoolean(4, false);
                        statement.executeUpdate();
                    }
                }

                connection.commit();
            }
            catch (SQLException e)
            {
                connection.rollback();
                throw e;
            }
        }
    }
}
