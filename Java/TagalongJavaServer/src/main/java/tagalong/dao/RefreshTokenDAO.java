package tagalong.dao;

import tagalong.grpc.RefreshToken;

import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

public interface RefreshTokenDAO
{
    void create(long userId, String tokenHash, Instant expiresAt, String wrappedPrivateKey) throws SQLException;

    Optional<RefreshToken> findByHash(String tokenHash) throws SQLException;

    // Marks the token as used and returns true, or false if it was already used or does not exist.
    boolean markUsed(String tokenHash) throws SQLException;

    void delete(String tokenHash) throws SQLException;

    void deleteForUser(long userId) throws SQLException;
}
