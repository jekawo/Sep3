package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserKeys;
import tagalong.database.DatabaseConnection;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.Optional;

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
        String sql = "SELECT id, email, username, name FROM users WHERE id = ?";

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
                + "FROM users WHERE id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setLong(1, id);
            return readCredentials(statement);
        }
    }

    @Override
    public Optional<UserCredentials> findCredentialsByLogin(String usernameOrEmail) throws SQLException {
        String sql = "SELECT id, email, username, name, password_hash, password_salt FROM users "
                + "WHERE lower(username) = lower(?) OR lower(email) = lower(?)";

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
                + "WHERE id = ?";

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
