package tagalong.dao;

import tagalong.grpc.InviteLink;

import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

public interface InviteLinkDAO
{
    InviteLink create(long tripId, long createdBy, String token, Instant expiresAt,
                      String wrappedTripKey) throws SQLException;

    Optional<InviteLink> findByToken(String token) throws SQLException;

    // Adds the member and saves their copy of the trip key together.
    void join(long tripId, long userId, String wrappedTripKey) throws SQLException;
}
