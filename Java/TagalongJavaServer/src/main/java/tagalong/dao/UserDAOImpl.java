package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserKeys;
import tagalong.database.DatabaseConnection;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/** PostgreSQL implementation of UserDAO. */
public class UserDAOImpl implements UserDAO {
    @Override
    public User create(String email, String username, String name, String passwordHash, String passwordSalt,
            UserKeys keys) throws SQLException {
        String sql = "INSERT INTO users (email, username, name, password_hash, password_salt, "
                + "public_key, wrapped_private_key, key_salt, recovery_wrapped_private_key) "
                + "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?) RETURNING id";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setString(1, email);
            statement.setString(2, username);
            statement.setString(3, name);
            statement.setString(4, passwordHash);
            statement.setString(5, passwordSalt);
            statement.setString(6, orNull(keys.getPublicKey()));
            statement.setString(7, orNull(keys.getWrappedPrivateKey()));
            statement.setString(8, orNull(keys.getKeySalt()));
            statement.setString(9, orNull(keys.getRecoveryWrappedPrivateKey()));

            try (ResultSet rs = statement.executeQuery()) {
                rs.next();
                User.Builder user = User.newBuilder()
                        .setId(rs.getLong("id"))
                        .setEmail(email)
                        .setUsername(username);
                if (name != null) {
                    user.setName(name);
                }
                return user.build();
            }
        }
    }

    @Override
    public Optional<User> findById(long id) throws SQLException {
        String sql = "SELECT id, email, username, name FROM users WHERE id = ? AND deleted_at IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setLong(1, id);

            try (ResultSet rs = statement.executeQuery()) {
                if (rs.next()) {
                    return Optional.of(toUser(rs));
                }
                return Optional.empty();
            }
        }
    }

    @Override
    public Optional<UserCredentials> findCredentialsById(long id) throws SQLException {
        String sql = "SELECT id, email, username, name, password_hash, password_salt "
                + "FROM users WHERE id = ? AND deleted_at IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setLong(1, id);
            return readCredentials(statement);
        }
    }

    @Override
    public Optional<UserCredentials> findCredentialsByLogin(String usernameOrEmail) throws SQLException {
        String sql = "SELECT id, email, username, name, password_hash, password_salt FROM users "
                + "WHERE (lower(username) = lower(?) OR lower(email) = lower(?)) AND deleted_at IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setString(1, usernameOrEmail);
            statement.setString(2, usernameOrEmail);
            return readCredentials(statement);
        }
    }

    @Override
    public boolean update(long userId, String email, String username, String name, String passwordHash,
            String passwordSalt, String wrappedPrivateKey, String keySalt, String recoveryWrappedPrivateKey)
            throws SQLException {
        String sql = "UPDATE users SET "
                + "email = COALESCE(?, email), "
                + "username = COALESCE(?, username), "
                + "name = COALESCE(?, name), "
                + "password_hash = COALESCE(?, password_hash), "
                + "password_salt = COALESCE(?, password_salt), "
                + "wrapped_private_key = COALESCE(?, wrapped_private_key), "
                + "key_salt = COALESCE(?, key_salt), "
                + "recovery_wrapped_private_key = COALESCE(?, recovery_wrapped_private_key) "
                + "WHERE id = ? AND deleted_at IS NULL";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setString(1, email); // setString(n, null) sends SQL NULL
            statement.setString(2, username);
            statement.setString(3, name);
            statement.setString(4, passwordHash);
            statement.setString(5, passwordSalt);
            statement.setString(6, wrappedPrivateKey);
            statement.setString(7, keySalt);
            statement.setString(8, recoveryWrappedPrivateKey);
            statement.setLong(9, userId);
            return statement.executeUpdate() == 1;
        }
    }

    // An unset proto string is "", which is stored as no value.
    private static String orNull(String value) {
        return value.isEmpty() ? null : value;
    }

    // Only removes what is listed here: new personal data in the schema must be added
    // (a column on users to the anonymizing UPDATE, a table with a user_id to the deletes).
    @Override
    public Optional<UserDeletion> delete(long userId) throws SQLException {
        try (Connection connection = DatabaseConnection.getConnection()) {
            connection.setAutoCommit(false);
            try {
                // FOR UPDATE locks the row, so two deletes of the same user cannot run at once.
                String email;
                String username;
                try (PreparedStatement statement = connection.prepareStatement(
                        "SELECT email, username FROM users WHERE id = ? AND deleted_at IS NULL FOR UPDATE")) {
                    statement.setLong(1, userId);
                    try (ResultSet rs = statement.executeQuery()) {
                        if (!rs.next()) {
                            connection.rollback();
                            return Optional.empty();
                        }
                        email = rs.getString("email");
                        username = rs.getString("username");
                    }
                }

                // Invites name the recipient by email or username, so they go before those change.
                try (PreparedStatement statement = connection.prepareStatement(
                        "DELETE FROM trip_direct_invites WHERE recipient IN (lower(?), lower(?))")) {
                    statement.setString(1, email);
                    statement.setString(2, username);
                    statement.executeUpdate();
                }

                // Trips nobody else is in. Everything in them goes with them, but their files do not,
                // so the names are read first.
                String soleMemberTrips = "SELECT t.id FROM trips t WHERE EXISTS "
                        + "(SELECT 1 FROM trip_members m WHERE m.trip_id = t.id AND m.user_id = ?) "
                        + "AND NOT EXISTS "
                        + "(SELECT 1 FROM trip_members m WHERE m.trip_id = t.id AND m.user_id <> ?)";
                List<String> storedFileNames = StoredFiles.inTrips(connection, soleMemberTrips, userId, userId);

                try (PreparedStatement statement = connection.prepareStatement(
                        "DELETE FROM trips WHERE id IN (" + soleMemberTrips + ")")) {
                    statement.setLong(1, userId);
                    statement.setLong(2, userId);
                    statement.executeUpdate();
                }

                // The user stays a member of shared trips, since their expenses and bookings belong to them.
                List<Long> tripIds = new ArrayList<>();
                try (PreparedStatement statement = connection.prepareStatement(
                        "UPDATE trip_members SET budget = NULL WHERE user_id = ? RETURNING trip_id")) {
                    statement.setLong(1, userId);
                    try (ResultSet rs = statement.executeQuery()) {
                        while (rs.next()) {
                            tripIds.add(rs.getLong("trip_id"));
                        }
                    }
                }

                for (String table : List.of("emergency_contacts", "notifications", "refresh_tokens", "trip_keys")) {
                    try (PreparedStatement statement = connection.prepareStatement(
                            "DELETE FROM " + table + " WHERE user_id = ?")) {
                        statement.setLong(1, userId);
                        statement.executeUpdate();
                    }
                }

                // A real username cannot contain @ and a real email must contain it,
                // so these never clash with an existing account. An empty hash matches no password.
                try (PreparedStatement statement = connection.prepareStatement(
                        "UPDATE users SET username = 'deleted-user@' || id, email = 'deleted-user-' || id, "
                                + "name = 'Deleted user', password_hash = '', password_salt = '', "
                                + "public_key = NULL, wrapped_private_key = NULL, key_salt = NULL, "
                                + "recovery_wrapped_private_key = NULL, "
                                + "deleted_at = now() WHERE id = ?")) {
                    statement.setLong(1, userId);
                    statement.executeUpdate();
                }

                connection.commit();
                return Optional.of(new UserDeletion(tripIds, storedFileNames));
            } catch (SQLException e) {
                connection.rollback();
                throw e;
            }
        }
    }

    /** Reads the first user of a query together with the password hash. */
    private Optional<UserCredentials> readCredentials(PreparedStatement statement) throws SQLException {
        try (ResultSet rs = statement.executeQuery()) {
            if (rs.next()) {
                return Optional.of(UserCredentials.newBuilder()
                        .setUser(toUser(rs))
                        .setPasswordHash(rs.getString("password_hash"))
                        .setPasswordSalt(rs.getString("password_salt"))
                        .build());
            }
            return Optional.empty();
        }
    }

    /** Builds a User from the current row. */
    private User toUser(ResultSet rs) throws SQLException {
        User.Builder user = User.newBuilder()
                .setId(rs.getLong("id"))
                .setEmail(rs.getString("email"))
                .setUsername(rs.getString("username"));

        // The column is optional, and a proto field cannot hold null.
        String name = rs.getString("name");
        if (name != null) {
            user.setName(name);
        }
        return user.build();
    }
}
