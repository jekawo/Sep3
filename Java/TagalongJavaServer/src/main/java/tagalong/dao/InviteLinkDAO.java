package tagalong.dao;

import tagalong.grpc.InviteLink;

import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

/** Storage of invite links. */
public interface InviteLinkDAO
{
    /** Stores a new link. The token given is its hash. */
    InviteLink create(long tripId, long createdBy, String token, Instant expiresAt,
                      String wrappedTripKey) throws SQLException;

    /** Finds a link by the hash of its token. */
    Optional<InviteLink> findByToken(String token) throws SQLException;

    // Adds the member and saves their copy of the trip key together.
    void join(long tripId, long userId, String wrappedTripKey) throws SQLException;
}
