package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;

import java.sql.SQLException;
import java.util.Optional;

public interface UserDAO {
    User create(String email, String username, String name, String passwordHash, String passwordSalt) throws SQLException;

    Optional<User> findById(long id) throws SQLException;

    Optional<UserCredentials> findCredentialsById(long id) throws SQLException;

    // Matches either the username or the email, ignoring case.
    Optional<UserCredentials> findCredentialsByLogin(String usernameOrEmail) throws SQLException;

    boolean update(long userId, String email, String username, String name, String passwordHash, String passwordSalt)
        throws SQLException;
}
