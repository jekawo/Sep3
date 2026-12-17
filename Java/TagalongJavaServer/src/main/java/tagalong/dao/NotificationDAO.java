package tagalong.dao;

import tagalong.grpc.Notification;

import java.sql.SQLException;
import java.util.List;

/** Storage of in-app notifications. */
public interface NotificationDAO {
    /** One row per user, in one transaction. Returns them in the order of userIds. */
    List<Notification> createForUsers(
        List<Long> userIds,
        String type,
        String title,
        String message,
        long tripId,
        long actorId,
        long referenceId,
        boolean markRead
    ) throws SQLException;

    /** Newest first. */
    List<Notification> findByUser(
        long userId,
        boolean unreadOnly,
        String type,
        int limit
    ) throws SQLException;

    /** Counts a user's unread notifications. */
    long countUnread(long userId) throws SQLException;

    /** False when the notification does not exist or belongs to another user. */
    boolean markRead(long userId, long notificationId) throws SQLException;

    /** Returns how many were unread. */
    long markAllRead(long userId) throws SQLException;

    /**
     * Marks the user's unread notifications of the type that point at the reference or the trip.
     * A reference also covers the other notifications about the same trip, since handling one invite
     * to a trip handles them all. Returns how many were unread.
     */
    long markReadMatching(long userId, String type, long referenceId, long tripId) throws SQLException;
}
