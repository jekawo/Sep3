package tagalong.dao;

import tagalong.grpc.DirectInvite;
import tagalong.grpc.PendingInvite;

import java.sql.SQLException;
import java.time.Instant;
import java.util.List;
import java.util.Optional;

/** Storage of direct invites. */
public interface DirectInviteDAO
{
    // The recipients are lower case emails or usernames, without duplicates.
    // An answered or expired invite to the same recipient is reopened. The caller makes sure
    // nobody with an open invite is invited again (see hasOpenInvite).
    List<DirectInvite> create(long tripId, long invitedBy, List<String> recipients,
                              Instant expiresAt) throws SQLException;

    // True if the user has an unanswered invite to the trip that has not expired,
    // whether it was sent to their username or their email.
    boolean hasOpenInvite(long tripId, long userId) throws SQLException;

    // Open invites addressed to the user. The trip only has its id filled in.
    List<PendingInvite> findPendingForUser(long userId) throws SQLException;

    // The invite if it is unanswered and addressed to the user. It may have expired.
    Optional<DirectInvite> findUnanswered(long inviteId, long userId) throws SQLException;

    // Adds the user to the trip and marks their invites to it as accepted.
    void accept(long tripId, long userId) throws SQLException;

    // False if the user has no unanswered invite with this id.
    boolean decline(long inviteId, long userId) throws SQLException;
}
