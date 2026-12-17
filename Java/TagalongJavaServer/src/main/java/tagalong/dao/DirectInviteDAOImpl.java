package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.database.Timestamps;
import tagalong.grpc.DirectInvite;
import tagalong.grpc.PendingInvite;
import tagalong.grpc.Trip;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/** PostgreSQL implementation of DirectInviteDAO. */
public class DirectInviteDAOImpl implements DirectInviteDAO
{
    // True when the invite "d" is addressed to the email or username of the user "u".
    // One user can have two invites to a trip: one by email and one by username.
    private static final String ADDRESSED_TO_USER =
            "d.recipient IN (lower(u.email), lower(u.username))";

    @Override
    public List<DirectInvite> create(long tripId, long invitedBy, List<String> recipients,
                                     Instant expiresAt) throws SQLException
    {
        String sql = "INSERT INTO trip_direct_invites (trip_id, recipient, expires_at, invited_by) "
                + "VALUES (?, ?, ?, ?) "
                + "ON CONFLICT (trip_id, recipient) DO UPDATE SET status = 'PENDING', "
                + "expires_at = EXCLUDED.expires_at, invited_by = EXCLUDED.invited_by, "
                + "created_at = now() "
                + "RETURNING id";

        try (Connection connection = DatabaseConnection.getConnection())
        {
            // All the invites are saved together or not at all.
            connection.setAutoCommit(false);
            try
            {
                List<DirectInvite> invites = new ArrayList<>();
                try (PreparedStatement statement = connection.prepareStatement(sql))
                {
                    for (String recipient : recipients)
                    {
                        statement.setLong(1, tripId);
                        statement.setString(2, recipient);
                        statement.setTimestamp(3, java.sql.Timestamp.from(expiresAt));
                        statement.setLong(4, invitedBy);

                        try (ResultSet rs = statement.executeQuery())
                        {
                            rs.next();
                            invites.add(DirectInvite.newBuilder()
                                    .setId(rs.getLong("id"))
                                    .setTripId(tripId)
                                    .setRecipient(recipient)
                                    .setExpiresAt(Timestamps.toProto(expiresAt))
                                    .build());
                        }
                    }
                }

                connection.commit();
                return invites;
            }
            catch (SQLException e)
            {
                connection.rollback();
                throw e;
            }
        }
    }

    @Override
    public boolean hasOpenInvite(long tripId, long userId) throws SQLException
    {
        String sql = "SELECT 1 FROM trip_direct_invites d JOIN users u ON " + ADDRESSED_TO_USER + " "
                + "WHERE d.trip_id = ? AND u.id = ? AND d.status = 'PENDING' AND d.expires_at > now()";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, tripId);
            statement.setLong(2, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                return rs.next();
            }
        }
    }

    @Override
    public List<PendingInvite> findPendingForUser(long userId) throws SQLException
    {
        // DISTINCT ON gives one row per trip, the newest invite first.
        // Trips the user has already joined are left out.
        String sql = "SELECT DISTINCT ON (d.trip_id) d.id, d.trip_id, d.recipient, d.created_at, "
                + "d.expires_at, d.invited_by, " + UserNames.shownUsername("i") + " AS invited_by_username "
                + "FROM trip_direct_invites d "
                + "JOIN users i ON i.id = d.invited_by "
                + "JOIN users u ON " + ADDRESSED_TO_USER + " "
                + "WHERE u.id = ? AND d.status = 'PENDING' AND d.expires_at > now() "
                + "AND NOT EXISTS (SELECT 1 FROM trip_members m "
                + "WHERE m.trip_id = d.trip_id AND m.user_id = u.id) "
                + "ORDER BY d.trip_id, d.created_at DESC";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                List<PendingInvite> invites = new ArrayList<>();
                while (rs.next())
                {
                    invites.add(PendingInvite.newBuilder()
                            .setId(rs.getLong("id"))
                            .setTrip(Trip.newBuilder().setId(rs.getLong("trip_id")))
                            .setInvitedById(rs.getLong("invited_by"))
                            .setInvitedByUsername(rs.getString("invited_by_username"))
                            .setRecipient(rs.getString("recipient"))
                            .setCreatedAt(Timestamps.toProto(rs.getTimestamp("created_at").toInstant()))
                            .setExpiresAt(Timestamps.toProto(rs.getTimestamp("expires_at").toInstant()))
                            .build());
                }
                return invites;
            }
        }
    }

    @Override
    public Optional<DirectInvite> findUnanswered(long inviteId, long userId) throws SQLException
    {
        String sql = "SELECT d.id, d.trip_id, d.recipient, d.expires_at "
                + "FROM trip_direct_invites d JOIN users u ON " + ADDRESSED_TO_USER + " "
                + "WHERE d.id = ? AND u.id = ? AND d.status = 'PENDING'";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, inviteId);
            statement.setLong(2, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                if (rs.next())
                {
                    return Optional.of(DirectInvite.newBuilder()
                            .setId(rs.getLong("id"))
                            .setTripId(rs.getLong("trip_id"))
                            .setRecipient(rs.getString("recipient"))
                            .setExpiresAt(Timestamps.toProto(rs.getTimestamp("expires_at").toInstant()))
                            .build());
                }
                return Optional.empty();
            }
        }
    }

    @Override
    public void accept(long tripId, long userId) throws SQLException
    {
        String inviteSql = "UPDATE trip_direct_invites d SET status = 'ACCEPTED' FROM users u "
                + "WHERE u.id = ? AND d.trip_id = ? AND d.status = 'PENDING' AND " + ADDRESSED_TO_USER;
        String memberSql = "INSERT INTO trip_members (trip_id, user_id) VALUES (?, ?) "
                + "ON CONFLICT DO NOTHING";

        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);
            try
            {
                try (PreparedStatement statement = connection.prepareStatement(inviteSql))
                {
                    statement.setLong(1, userId);
                    statement.setLong(2, tripId);
                    statement.executeUpdate();
                }

                try (PreparedStatement statement = connection.prepareStatement(memberSql))
                {
                    statement.setLong(1, tripId);
                    statement.setLong(2, userId);
                    statement.executeUpdate();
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

    @Override
    public boolean decline(long inviteId, long userId) throws SQLException
    {
        // Declines all the user's invites to that trip, so it does not stay in the pending list.
        String sql = "UPDATE trip_direct_invites d SET status = 'DECLINED' FROM users u "
                + "WHERE u.id = ? AND d.status = 'PENDING' AND " + ADDRESSED_TO_USER + " "
                + "AND d.trip_id = (SELECT d.trip_id FROM trip_direct_invites d "
                + "WHERE d.id = ? AND d.status = 'PENDING' AND " + ADDRESSED_TO_USER + ")";

        // The copy of the trip key made for this invite is no longer needed.
        String keySql = "DELETE FROM trip_keys k WHERE k.user_id = ? "
                + "AND k.trip_id = (SELECT trip_id FROM trip_direct_invites WHERE id = ?) "
                + "AND NOT EXISTS (SELECT 1 FROM trip_members m "
                + "WHERE m.trip_id = k.trip_id AND m.user_id = k.user_id)";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);
            statement.setLong(2, inviteId);
            if (statement.executeUpdate() == 0)
            {
                return false;
            }

            try (PreparedStatement keys = connection.prepareStatement(keySql))
            {
                keys.setLong(1, userId);
                keys.setLong(2, inviteId);
                keys.executeUpdate();
            }
            return true;
        }
    }
}
