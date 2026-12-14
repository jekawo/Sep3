package tagalong.server;

import tagalong.grpc.CreateUserRequest;
import tagalong.grpc.GetCredentialsByLoginRequest;
import tagalong.grpc.GetUserByIdRequest;
import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserServiceGrpc;
import tagalong.grpc.UpdateUserRequest;
import tagalong.grpc.UpdateUserResult;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import tagalong.dao.UserDAO;

import java.sql.SQLException;
import java.util.Optional;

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
                    .withDescription("email, username, password_hash og password_salt skal udfyldes")
                    .asRuntimeException());
            return;
        }

        // Login accepts either a username or an email, so a username must not look like
        // an email.
        if (request.getUsername().contains("@")) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("Brugernavnet må ikke indeholde @")
                    .asRuntimeException());
            return;
        }

        // Optional: a blank name is stored as no name.
        String name = request.hasName() && !request.getName().isBlank() ? request.getName().trim() : null;

        try {
            User user = userDAO.create(request.getEmail().trim().toLowerCase(),
                    request.getUsername().trim(), name, request.getPasswordHash(),
                    request.getPasswordSalt());
            responseObserver.onNext(user);
            responseObserver.onCompleted();
        } catch (SQLException e) {
            if (UNIQUE_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("E-mailen eller brugernavnet er allerede i brug")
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
                            .withDescription("Bruger findes ikke")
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
                    .withDescription("password_hash og password_salt skal sendes sammen")
                    .asRuntimeException());
            return;
        }

        String email = request.hasEmail() ? request.getEmail().toLowerCase().trim() : null;
        String username = request.hasUsername() ? request.getUsername().trim() : null;
        String name = request.hasName() ? request.getName().trim() : null;
        String salt = request.hasPasswordSalt() ? request.getPasswordSalt() : null;
        String password = request.hasPasswordHash() ? request.getPasswordHash() : null;

        // A sent field must have a value; leave it out to keep the current one.
        if (isBlank(email) || isBlank(username) || isBlank(name) || isBlank(password) || isBlank(salt)) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("Felter der sendes, må ikke være tomme")
                    .asRuntimeException());
            return;
        }

        // The same rule as createUser: login accepts a username or an email.
        if (username != null && username.contains("@")) {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("Brugernavnet må ikke indeholde @")
                    .asRuntimeException());
            return;
        }

        boolean nothingToUpdate = email == null && username == null && name == null && password == null;

        try {
            // The UPDATE matches the user even when no field changes, so an empty request never reaches it.
            boolean updated = !nothingToUpdate
                    && userDAO.update(request.getUserId(), email, username, name, password, salt);

            if (!updated) {
                boolean userExists = userDAO.findById(request.getUserId()).isPresent();
                if (!userExists) {
                    responseObserver.onError(Status.NOT_FOUND.withDescription("Bruger findes ikke").asRuntimeException());
                    return;
                }
                if (!nothingToUpdate) {
                    // The user existed when the update ran but not when we looked, or the reverse.
                    responseObserver.onError(Status.ABORTED.withDescription("Brugeren blev ændret samtidig, prøv igen").asRuntimeException());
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
                        .withDescription("E-mailen eller brugernavnet er allerede i brug")
                        .asRuntimeException());
            } else {
                responseObserver.onError(internalError(e));
            }
        }
    }

    // Null means "not sent", which is allowed.
    private static boolean isBlank(String value) {
        return value != null && value.isBlank();
    }

    private void respond(Optional<UserCredentials> credentials,
            StreamObserver<UserCredentials> responseObserver) {
        credentials.ifPresentOrElse(
                found -> {
                    responseObserver.onNext(found);
                    responseObserver.onCompleted();
                },
                () -> responseObserver.onError(Status.NOT_FOUND
                        .withDescription("Bruger findes ikke")
                        .asRuntimeException()));
    }

    private io.grpc.StatusRuntimeException internalError(SQLException e) {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Databasefejl").asRuntimeException();
    }
}