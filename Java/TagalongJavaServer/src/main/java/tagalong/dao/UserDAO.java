package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserKeys;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

/** Storage of user accounts. */
public interface UserDAO {
    // The keys are saved in the same statement, so there is never an account without them.
    User create(String email, String username, String name, String passwordHash, String passwordSalt,
        UserKeys keys) throws SQLException;

    /** Finds a user by id. */
    Optional<User> findById(long id) throws SQLException;

    /** Finds a user with the password hash, for checking a password. */
    Optional<UserCredentials> findCredentialsById(long id) throws SQLException;

    // Matches either the username or the email, ignoring case.
    Optional<UserCredentials> findCredentialsByLogin(String usernameOrEmail) throws SQLException;

    // Null means unchanged.
    boolean update(long userId, String email, String username, String name, String passwordHash, String passwordSalt,
        String wrappedPrivateKey, String keySalt, String recoveryWrappedPrivateKey) throws SQLException;

    // Removes the user's personal data and anonymizes the account, all in one transaction.
    // Returns the trips the user is still a member of and the files of the trips that were deleted,
    // or empty if there is no such user.
    Optional<UserDeletion> delete(long userId) throws SQLException;
}
