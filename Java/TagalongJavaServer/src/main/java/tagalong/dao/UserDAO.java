package tagalong.dao;

import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface UserDAO {
    User create(String email, String username, String name, String passwordHash, String passwordSalt) throws SQLException;

    Optional<User> findById(long id) throws SQLException;

    Optional<UserCredentials> findCredentialsById(long id) throws SQLException;

    // Matches either the username or the email, ignoring case.
    Optional<UserCredentials> findCredentialsByLogin(String usernameOrEmail) throws SQLException;

    boolean update(long userId, String email, String username, String name, String passwordHash, String passwordSalt)
        throws SQLException;

    // Removes the user's personal data and anonymizes the account, all in one transaction.
    // Returns the trips the user is still a member of, or empty if there is no such user.
    Optional<List<Long>> delete(long userId) throws SQLException;
}
