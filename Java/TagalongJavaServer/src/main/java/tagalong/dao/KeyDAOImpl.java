package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.TripKey;
import tagalong.grpc.TripKeyRecipient;
import tagalong.grpc.UserKeys;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/** PostgreSQL implementation of KeyDAO. */
public class KeyDAOImpl implements KeyDAO
{
    // Also used by the invite link DAO, which saves a copy in the same transaction as the membership.
    static final String UPSERT = "INSERT INTO trip_keys (trip_id, user_id, wrapped_key, server_wrapped) "
            + "VALUES (?, ?, ?, ?) ON CONFLICT (trip_id, user_id) DO UPDATE SET "
            + "wrapped_key = EXCLUDED.wrapped_key, server_wrapped = EXCLUDED.server_wrapped";

    @Override
    public Optional<UserKeys> findUserKeys(long userId) throws SQLException
    {
        String sql = "SELECT COALESCE(public_key, '') AS public_key, "
                + "COALESCE(wrapped_private_key, '') AS wrapped_private_key, "
                + "COALESCE(key_salt, '') AS key_salt, "
                + "COALESCE(recovery_wrapped_private_key, '') AS recovery_wrapped_private_key "
                + "FROM users WHERE id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                if (!rs.next())
                {
                    return Optional.empty();
                }
                return Optional.of(UserKeys.newBuilder()
                        .setPublicKey(rs.getString("public_key"))
                        .setWrappedPrivateKey(rs.getString("wrapped_private_key"))
                        .setKeySalt(rs.getString("key_salt"))
                        .setRecoveryWrappedPrivateKey(rs.getString("recovery_wrapped_private_key"))
                        .build());
            }
        }
    }

    @Override
    public void setUserKeysIfNone(long userId, UserKeys keys) throws SQLException
    {
        // One statement, so two simultaneous first logins cannot both save their pair.
        String sql = "UPDATE users SET public_key = ?, wrapped_private_key = ?, key_salt = ?, "
                + "recovery_wrapped_private_key = ? WHERE id = ? AND public_key IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, keys.getPublicKey());
            statement.setString(2, keys.getWrappedPrivateKey());
            statement.setString(3, keys.getKeySalt());
            statement.setString(4, keys.getRecoveryWrappedPrivateKey());
            statement.setLong(5, userId);
            statement.executeUpdate();
        }
    }

    @Override
    public Optional<TripKey> findTripKey(long tripId, long userId) throws SQLException
    {
        return query("SELECT * FROM trip_keys WHERE trip_id = ? AND user_id = ?", tripId, userId)
                .stream().findFirst();
    }

    @Override
    public List<TripKeyRecipient> findRecipients(long tripId) throws SQLException
    {
        String sql = "SELECT u.id, COALESCE(u.public_key, '') AS public_key FROM users u WHERE u.id IN ("
                + "SELECT m.user_id FROM trip_members m WHERE m.trip_id = ? "
                + "UNION SELECT i.id FROM users i JOIN trip_direct_invites d "
                + "ON d.recipient IN (lower(i.email), lower(i.username)) "
                + "WHERE d.trip_id = ? AND d.status = 'PENDING' AND d.expires_at > now())";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, tripId);
            statement.setLong(2, tripId);

            try (ResultSet rs = statement.executeQuery())
            {
                List<TripKeyRecipient> recipients = new ArrayList<>();
                while (rs.next())
                {
                    recipients.add(TripKeyRecipient.newBuilder()
                            .setUserId(rs.getLong("id"))
                            .setPublicKey(rs.getString("public_key"))
                            .build());
                }
                return recipients;
            }
        }
    }

    @Override
    public boolean createTripKeys(long tripId, List<TripKey> keys) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);
            try
            {
                // Locking the trip makes a second request wait, and then see the first one's keys.
                try (PreparedStatement lock = connection.prepareStatement(
                        "SELECT id FROM trips WHERE id = ? FOR UPDATE"))
                {
                    lock.setLong(1, tripId);
                    lock.executeQuery().close();
                }

                try (PreparedStatement existing = connection.prepareStatement(
                        "SELECT 1 FROM trip_keys WHERE trip_id = ? LIMIT 1"))
                {
                    existing.setLong(1, tripId);
                    try (ResultSet rs = existing.executeQuery())
                    {
                        if (rs.next())
                        {
                            connection.rollback();
                            return false;
                        }
                    }
                }

                upsert(connection, keys);
                connection.commit();
                return true;
            }
            catch (SQLException e)
            {
                connection.rollback();
                throw e;
            }
        }
    }

    @Override
    public void saveTripKeys(List<TripKey> keys) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);
            try
            {
                upsert(connection, keys);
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
    public List<TripKey> findServerWrapped(long userId) throws SQLException
    {
        return query("SELECT * FROM trip_keys WHERE user_id = ? AND server_wrapped", userId);
    }

    @Override
    public void replaceServerWrapped(TripKey key) throws SQLException
    {
        String sql = "UPDATE trip_keys SET wrapped_key = ?, server_wrapped = FALSE "
                + "WHERE trip_id = ? AND user_id = ? AND server_wrapped";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, key.getWrappedKey());
            statement.setLong(2, key.getTripId());
            statement.setLong(3, key.getUserId());
            statement.executeUpdate();
        }
    }

    /** Inserts the copies, replacing any that exist. */
    private static void upsert(Connection connection, List<TripKey> keys) throws SQLException
    {
        try (PreparedStatement statement = connection.prepareStatement(UPSERT))
        {
            for (TripKey key : keys)
            {
                statement.setLong(1, key.getTripId());
                statement.setLong(2, key.getUserId());
                statement.setString(3, key.getWrappedKey());
                statement.setBoolean(4, key.getServerWrapped());
                statement.addBatch();
            }
            statement.executeBatch();
        }
    }

    /** Runs a trip key query with numeric parameters. */
    private static List<TripKey> query(String sql, long... parameters) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            for (int i = 0; i < parameters.length; i++)
            {
                statement.setLong(i + 1, parameters[i]);
            }

            try (ResultSet rs = statement.executeQuery())
            {
                List<TripKey> keys = new ArrayList<>();
                while (rs.next())
                {
                    keys.add(TripKey.newBuilder()
                            .setTripId(rs.getLong("trip_id"))
                            .setUserId(rs.getLong("user_id"))
                            .setWrappedKey(rs.getString("wrapped_key"))
                            .setServerWrapped(rs.getBoolean("server_wrapped"))
                            .build());
                }
                return keys;
            }
        }
    }
}
