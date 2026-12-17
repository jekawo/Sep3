package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.NotificationDAO;
import tagalong.grpc.CountUnreadRequest;
import tagalong.grpc.CountUnreadResponse;
import tagalong.grpc.CreateNotificationsRequest;
import tagalong.grpc.CreateNotificationsResponse;
import tagalong.grpc.ListNotificationsRequest;
import tagalong.grpc.ListNotificationsResponse;
import tagalong.grpc.MarkAllReadRequest;
import tagalong.grpc.MarkAllReadResponse;
import tagalong.grpc.MarkReadMatchingRequest;
import tagalong.grpc.MarkReadRequest;
import tagalong.grpc.NotificationServiceGrpc;

import java.sql.SQLException;
import java.util.LinkedHashSet;
import java.util.List;

/** gRPC service for in-app notifications. */
public class NotificationServiceImpl extends NotificationServiceGrpc.NotificationServiceImplBase {

    private static final String FOREIGN_KEY_VIOLATION = "23503";
    private static final int MAX_TYPE = 50;
    private static final int MAX_TITLE = 150;
    private static final int MAX_MESSAGE = 500;
    private static final int MAX_RECIPIENTS = 200;
    private static final int DEFAULT_LIMIT = 50;
    private static final int MAX_LIMIT = 200;

    private final NotificationDAO notificationDAO;

    public NotificationServiceImpl(NotificationDAO notificationDAO) {
        this.notificationDAO = notificationDAO;
    }

    @Override
    public void createNotifications(CreateNotificationsRequest request,
                                    StreamObserver<CreateNotificationsResponse> responseObserver) {
        String type = request.getType().trim();
        String title = request.getTitle().trim();
        String message = request.getMessage().trim();

        // The same person twice would get the notification twice.
        List<Long> userIds = List.copyOf(new LinkedHashSet<>(request.getUserIdsList()));

        if (userIds.isEmpty() || userIds.size() > MAX_RECIPIENTS || userIds.stream().anyMatch(id -> id <= 0)) {
            responseObserver.onError(invalid("There must be 1-" + MAX_RECIPIENTS + " valid recipients"));
            return;
        }
        if (type.isEmpty() || type.length() > MAX_TYPE) {
            responseObserver.onError(invalid("Type must be 1-" + MAX_TYPE + " characters"));
            return;
        }
        if (title.isEmpty() || title.length() > MAX_TITLE) {
            responseObserver.onError(invalid("Title must be 1-" + MAX_TITLE + " characters"));
            return;
        }
        if (message.length() > MAX_MESSAGE) {
            responseObserver.onError(invalid("Message must be at most " + MAX_MESSAGE + " characters"));
            return;
        }

        try {
            var created = notificationDAO.createForUsers(userIds, type, title, message,
                    request.getTripId(), request.getActorId(), request.getReferenceId(), request.getMarkRead());

            responseObserver.onNext(CreateNotificationsResponse.newBuilder()
                    .addAllNotifications(created)
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            if (FOREIGN_KEY_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.NOT_FOUND
                        .withDescription("User or trip does not exist")
                        .asRuntimeException());
            }
            else {
                databaseError(e, responseObserver);
            }
        }
    }

    @Override
    public void listNotifications(ListNotificationsRequest request,
                                  StreamObserver<ListNotificationsResponse> responseObserver) {
        if (request.getUserId() <= 0) {
            responseObserver.onError(invalid("Invalid user id"));
            return;
        }

        int limit = request.getLimit() <= 0 ? DEFAULT_LIMIT : Math.min(request.getLimit(), MAX_LIMIT);

        try {
            var notifications = notificationDAO.findByUser(
                    request.getUserId(), request.getUnreadOnly(), request.getType().trim(), limit);

            responseObserver.onNext(ListNotificationsResponse.newBuilder()
                    .addAllNotifications(notifications)
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            databaseError(e, responseObserver);
        }
    }

    @Override
    public void countUnread(CountUnreadRequest request, StreamObserver<CountUnreadResponse> responseObserver) {
        if (request.getUserId() <= 0) {
            responseObserver.onError(invalid("Invalid user id"));
            return;
        }

        try {
            responseObserver.onNext(CountUnreadResponse.newBuilder()
                    .setCount(notificationDAO.countUnread(request.getUserId()))
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            databaseError(e, responseObserver);
        }
    }

    @Override
    public void markRead(MarkReadRequest request, StreamObserver<Empty> responseObserver) {
        if (request.getUserId() <= 0 || request.getNotificationId() <= 0) {
            responseObserver.onError(invalid("Invalid user or notification id"));
            return;
        }

        try {
            if (!notificationDAO.markRead(request.getUserId(), request.getNotificationId())) {
                // Someone else's notification looks the same as one that does not exist.
                responseObserver.onError(Status.NOT_FOUND
                        .withDescription("The notification does not exist")
                        .asRuntimeException());
                return;
            }

            responseObserver.onNext(Empty.getDefaultInstance());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            databaseError(e, responseObserver);
        }
    }

    @Override
    public void markAllRead(MarkAllReadRequest request, StreamObserver<MarkAllReadResponse> responseObserver) {
        if (request.getUserId() <= 0) {
            responseObserver.onError(invalid("Invalid user id"));
            return;
        }

        try {
            responseObserver.onNext(MarkAllReadResponse.newBuilder()
                    .setUpdated(notificationDAO.markAllRead(request.getUserId()))
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            databaseError(e, responseObserver);
        }
    }

    @Override
    public void markReadMatching(MarkReadMatchingRequest request,
                                 StreamObserver<MarkAllReadResponse> responseObserver) {
        String type = request.getType().trim();

        if (request.getUserId() <= 0 || type.isEmpty()
                || (request.getReferenceId() <= 0 && request.getTripId() <= 0)) {
            responseObserver.onError(invalid("The user, the type and a reference or trip are required"));
            return;
        }

        try {
            responseObserver.onNext(MarkAllReadResponse.newBuilder()
                    .setUpdated(notificationDAO.markReadMatching(
                            request.getUserId(), type, request.getReferenceId(), request.getTripId()))
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            databaseError(e, responseObserver);
        }
    }

    /** Reports a database failure to the caller. */
    private void databaseError(SQLException e, StreamObserver<?> responseObserver) {
        e.printStackTrace();
        responseObserver.onError(Status.INTERNAL
                .withDescription("Database error")
                .asRuntimeException());
    }

    /** An INVALID_ARGUMENT error with the message. */
    private StatusRuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }
}
