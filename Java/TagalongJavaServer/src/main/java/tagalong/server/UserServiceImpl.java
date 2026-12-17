package tagalong.server;

import tagalong.grpc.CreateUserRequest;
import tagalong.grpc.DeleteUserRequest;
import tagalong.grpc.DeleteUserResult;
import tagalong.grpc.GetCredentialsByLoginRequest;
import tagalong.grpc.GetUserByIdRequest;
import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserKeys;
import tagalong.grpc.UserServiceGrpc;
import tagalong.grpc.UpdateUserRequest;
import tagalong.grpc.UpdateUserResult;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import tagalong.dao.UserDAO;

import java.sql.SQLException;
import java.util.Optional;

/** gRPC service for user accounts. */
public class UserServiceImpl extends UserServiceGrpc.UserServiceImplBase {
    private static final String UNIQUE_VIOLATION = "23505";

    private final UserDAO userDAO;

    public UserServiceImpl(UserDAO userDAO) {
        this.userDAO = userDAO;
    }

    @Override
    public void createUser(CreateUserRequest request, StreamObserver<User> responseObserver) {
        if (request.getEmail().isBlank() || request.getUsername().isBlank()
                || request.getPasswordHash().isBlank() || request.getPasswordSalt().isBlank()) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("email, username, password_hash and password_salt must be filled in")
                    .asRuntimeException());
            return;
        }

        // Login accepts either a username or an email, so a username must not look like
        // an email.
        if (request.getUsername().contains("@")) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("The username cannot contain @")
                    .asRuntimeException());
            return;
        }

        // Optional: a blank name is stored as no name.
        String name = request.hasName() && !request.getName().isBlank() ? request.getName().trim() : null;

        try {
            User user = userDAO.create(request.getEmail().trim().toLowerCase(),
                    request.getUsername().trim(), name, request.getPasswordHash(),
                    request.getPasswordSalt(), UserKeys.newBuilder()
                            .setPublicKey(request.getPublicKey())
                            .setWrappedPrivateKey(request.getWrappedPrivateKey())
                            .setKeySalt(request.getKeySalt())
                            .setRecoveryWrappedPrivateKey(request.getRecoveryWrappedPrivateKey())
                            .build());
            responseObserver.onNext(user);
            responseObserver.onCompleted();
        } catch (SQLException e) {
            if (UNIQUE_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("The email or username is already in use")
                        .asRuntimeException());
            } else {
                responseObserver.onError(internalError(e));
            }
        }
    }

    @Override
    public void getUserById(GetUserByIdRequest request, StreamObserver<User> responseObserver) {
        try {
            userDAO.findById(request.getId()).ifPresentOrElse(
                    user -> {
                        responseObserver.onNext(user);
                        responseObserver.onCompleted();
                    },
                    () -> responseObserver.onError(Status.NOT_FOUND
                            .withDescription("The user does not exist")
                            .asRuntimeException()));
        } catch (SQLException e) {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void getCredentialsById(GetUserByIdRequest request,
            StreamObserver<UserCredentials> responseObserver) {
        try {
            respond(userDAO.findCredentialsById(request.getId()), responseObserver);
        } catch (SQLException e) {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void getCredentialsByLogin(GetCredentialsByLoginRequest request,
            StreamObserver<UserCredentials> responseObserver) {
        try {
            respond(userDAO.findCredentialsByLogin(request.getUsernameOrEmail().trim()),
                    responseObserver);
        } catch (SQLException e) {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void updateUser(UpdateUserRequest request, StreamObserver<UpdateUserResult> responseObserver) {
        if (request.hasPasswordHash() != request.hasPasswordSalt()) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("password_hash and password_salt must be sent together")
                    .asRuntimeException());
            return;
        }

        String email = request.hasEmail() ? request.getEmail().toLowerCase().trim() : null;
        String username = request.hasUsername() ? request.getUsername().trim() : null;
        String name = request.hasName() ? request.getName().trim() : null;
        String salt = request.hasPasswordSalt() ? request.getPasswordSalt() : null;
        String password = request.hasPasswordHash() ? request.getPasswordHash() : null;

        String wrappedKey = request.hasWrappedPrivateKey() ? request.getWrappedPrivateKey() : null;
        String keySalt = request.hasKeySalt() ? request.getKeySalt() : null;
        String recoveryKey = request.hasRecoveryWrappedPrivateKey() ? request.getRecoveryWrappedPrivateKey() : null;

        // A sent field must have a value; leave it out to keep the current one.
        if (isBlank(email) || isBlank(username) || isBlank(name) || isBlank(password) || isBlank(salt)
                || isBlank(wrappedKey) || isBlank(keySalt) || isBlank(recoveryKey)) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("Fields that are sent cannot be empty")
                    .asRuntimeException());
            return;
        }

        // The same rule as createUser: login accepts a username or an email.
        if (username != null && username.contains("@")) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("The username cannot contain @")
                    .asRuntimeException());
            return;
        }

        boolean nothingToUpdate = email == null && username == null && name == null && password == null
                && wrappedKey == null && keySalt == null && recoveryKey == null;

        try {
            // The UPDATE matches the user even when no field changes, so an empty request never reaches it.
            boolean updated = !nothingToUpdate
                    && userDAO.update(request.getUserId(), email, username, name, password, salt,
                    wrappedKey, keySalt, recoveryKey);

            if (!updated) {
                boolean userExists = userDAO.findById(request.getUserId()).isPresent();
                if (!userExists) {
                    responseObserver.onError(Status.NOT_FOUND.withDescription("The user does not exist").asRuntimeException());
                    return;
                }
                if (!nothingToUpdate) {
                    // The user existed when the update ran but not when we looked, or the reverse.
                    responseObserver.onError(Status.ABORTED.withDescription("The user was changed at the same time, try again").asRuntimeException());
                    return;
                }
                // Nothing was sent, so nothing changed: answer with updated = false.
            }

            var result = UpdateUserResult.newBuilder().setUpdated(updated).build();
            responseObserver.onNext(result);
            responseObserver.onCompleted();
        } catch (SQLException e) {
            if (UNIQUE_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("The email or username is already in use")
                        .asRuntimeException());
            } else {
                responseObserver.onError(internalError(e));
            }
        }
    }

    @Override
    public void deleteUser(DeleteUserRequest request, StreamObserver<DeleteUserResult> responseObserver) {
        try {
            userDAO.delete(request.getUserId()).ifPresentOrElse(
                    deletion -> {
                        responseObserver.onNext(DeleteUserResult.newBuilder()
                                .addAllTripIds(deletion.tripIds())
                                .addAllStoredFileNames(deletion.storedFileNames())
                                .build());
                        responseObserver.onCompleted();
                    },
                    () -> responseObserver.onError(Status.NOT_FOUND
                            .withDescription("The user does not exist")
                            .asRuntimeException()));
        } catch (SQLException e) {
            responseObserver.onError(internalError(e));
        }
    }

    // Null means "not sent", which is allowed.
    private static boolean isBlank(String value) {
        return value != null && value.isBlank();
    }

    /** Returns the user, or NOT_FOUND. */
    private void respond(Optional<UserCredentials> credentials,
            StreamObserver<UserCredentials> responseObserver) {
        credentials.ifPresentOrElse(
                found -> {
                    responseObserver.onNext(found);
                    responseObserver.onCompleted();
                },
                () -> responseObserver.onError(Status.NOT_FOUND
                        .withDescription("The user does not exist")
                        .asRuntimeException()));
    }

    /** An INTERNAL error for a database failure. */
    private io.grpc.StatusRuntimeException internalError(SQLException e) {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Database error").asRuntimeException();
    }
}