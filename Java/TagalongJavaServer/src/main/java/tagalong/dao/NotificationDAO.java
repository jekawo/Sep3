package tagalong.dao;

import tagalong.grpc.Notification;

import java.sql.SQLException;
import java.util.List;

public interface NotificationDAO {
    /** One row per user, in one transaction. Returns them in the order of userIds. */
    List<Notification> createForUsers(
        List<Long> userIds,
        String type,
        String title,
        String message,
        long tripId
    ) throws SQLException;

    /** Newest first. */
    List<Notification> findByUser(
        long userId,
        boolean unreadOnly,
        int limit
    ) throws SQLException;

    long countUnread(long userId) throws SQLException;

    /** False when the notification does not exist or belongs to another user. */
    boolean markRead(long userId, long notificationId) throws SQLException;

    /** Returns how many were unread. */
    long markAllRead(long userId) throws SQLException;
}
