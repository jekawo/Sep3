package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.database.DatabaseConnection;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.Optional;

public class UserDAOImpl implements UserDAO {
    @Override
    public User create(String email, String username, String name, String passwordHash, String passwordSalt)
            throws SQLException {
        String sql = "INSERT INTO users (email, username, name, password_hash, password_salt) "
                + "VALUES (?, ?, ?, ?, ?) RETURNING id";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setString(1, email);
            statement.setString(2, username);
            statement.setString(3, name);
            statement.setString(4, passwordHash);
            statement.setString(5, passwordSalt);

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
            String passwordSalt) throws SQLException {
        String sql = "UPDATE users SET "
                + "email = COALESCE(?, email), "
                + "username = COALESCE(?, username), "
                + "name = COALESCE(?, name), "
                + "password_hash = COALESCE(?, password_hash), "
                + "password_salt = COALESCE(?, password_salt) "
                + "WHERE id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setString(1, email); // setString(n, null) sends SQL NULL
            statement.setString(2, username);
            statement.setString(3, name);
            statement.setString(4, passwordHash);
            statement.setString(5, passwordSalt);
            statement.setLong(6, userId);
            return statement.executeUpdate() == 1;
        }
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
