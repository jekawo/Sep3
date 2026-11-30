package tagalong.dao;

import tagalong.grpc.InviteLink;

import java.sql.SQLException;
import java.time.Instant;
import java.util.Optional;

public interface InviteLinkDAO
{
    InviteLink create(long tripId, long createdBy, String token, Instant expiresAt)
            throws SQLException;

    Optional<InviteLink> findByToken(String token) throws SQLException;
}
