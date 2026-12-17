package tagalong.dao;

import com.google.protobuf.Timestamp;
import tagalong.database.DatabaseConnection;
import tagalong.grpc.RefreshToken;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

/** PostgreSQL implementation of RefreshTokenDAO. */
public class RefreshTokenDAOImpl implements RefreshTokenDAO
{
    @Override
    public void create(long userId, String tokenHash, Instant expiresAt, String wrappedPrivateKey)
            throws SQLException
    {
        String sql = "INSERT INTO refresh_tokens (user_id, token_hash, expires_at, wrapped_private_key) "
                + "VALUES (?, ?, ?, ?)";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);
            statement.setString(2, tokenHash);
            statement.setTimestamp(3, java.sql.Timestamp.from(expiresAt));
            statement.setString(4, wrappedPrivateKey.isEmpty() ? null : wrappedPrivateKey);
            statement.executeUpdate();
        }
    }

    @Override
    public Optional<RefreshToken> findByHash(String tokenHash) throws SQLException
    {
        String sql = "SELECT user_id, token_hash, expires_at, used, "
                + "COALESCE(wrapped_private_key, '') AS wrapped_private_key FROM refresh_tokens "
                + "WHERE token_hash = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, tokenHash);

            try (ResultSet rs = statement.executeQuery())
            {
                if (!rs.next())
                {
                    return Optional.empty();
                }

                Instant expiresAt = rs.getTimestamp("expires_at").toInstant();
                return Optional.of(RefreshToken.newBuilder()
                        .setUserId(rs.getLong("user_id"))
                        .setTokenHash(rs.getString("token_hash"))
                        .setExpiresAt(Timestamp.newBuilder()
                                .setSeconds(expiresAt.getEpochSecond())
                                .setNanos(expiresAt.getNano()))
                        .setUsed(rs.getBoolean("used"))
                        .setWrappedPrivateKey(rs.getString("wrapped_private_key"))
                        .build());
            }
        }
    }

    @Override
    public boolean markUsed(String tokenHash) throws SQLException
    {
        // Checking and changing happen in one statement. If two requests arrive at the same time,
        // the database lets only one of them change the row.
        // A used token has no further need for the key, so it is removed.
        String sql = "UPDATE refresh_tokens SET used = TRUE, wrapped_private_key = NULL "
                + "WHERE token_hash = ? AND used = FALSE";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, tokenHash);
            return statement.executeUpdate() == 1;
        }
    }

    @Override
    public void delete(String tokenHash) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement =
                     connection.prepareStatement("DELETE FROM refresh_tokens WHERE token_hash = ?"))
        {
            statement.setString(1, tokenHash);
            statement.executeUpdate();
        }
    }

    @Override
    public void deleteForUser(long userId) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement =
                     connection.prepareStatement("DELETE FROM refresh_tokens WHERE user_id = ?"))
        {
            statement.setLong(1, userId);
            statement.executeUpdate();
        }
    }
}
