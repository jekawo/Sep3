package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserKeys;

import java.sql.SQLException;
import java.util.Optional;

public interface UserDAO {
    // The keys are saved in the same statement, so there is never an account without them.
    User create(String email, String username, String name, String passwordHash, String passwordSalt,
        UserKeys keys) throws SQLException;

    Optional<User> findById(long id) throws SQLException;

    Optional<UserCredentials> findCredentialsById(long id) throws SQLException;

    // Matches either the username or the email, ignoring case.
    Optional<UserCredentials> findCredentialsByLogin(String usernameOrEmail) throws SQLException;

    // Null means unchanged.
    boolean update(long userId, String email, String username, String name, String passwordHash, String passwordSalt,
        String wrappedPrivateKey, String keySalt, String recoveryWrappedPrivateKey) throws SQLException;
}
