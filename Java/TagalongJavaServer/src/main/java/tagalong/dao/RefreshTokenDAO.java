package tagalong.dao;

import tagalong.grpc.RefreshToken;

import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

/** Storage of refresh tokens, identified by their hash. */
public interface RefreshTokenDAO
{
    /** Stores a new token with the user's wrapped private key. */
    void create(long userId, String tokenHash, Instant expiresAt, String wrappedPrivateKey) throws SQLException;

    /** Finds a token by its hash. */
    Optional<RefreshToken> findByHash(String tokenHash) throws SQLException;

    // Marks the token as used and returns true, or false if it was already used or does not exist.
    boolean markUsed(String tokenHash) throws SQLException;

    /** Deletes one token. */
    void delete(String tokenHash) throws SQLException;

    /** Deletes all of a user's tokens. */
    void deleteForUser(long userId) throws SQLException;
}
