package tagalong.server;

import tagalong.grpc.CreateUserRequest;
import tagalong.grpc.GetCredentialsByLoginRequest;
import tagalong.grpc.GetUserByIdRequest;
import tagalong.grpc.User;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.UserServiceGrpc;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import tagalong.dao.UserDAO;

import java.sql.SQLException;
import java.util.Optional;

public class UserServiceImpl extends UserServiceGrpc.UserServiceImplBase
{
    private static final String UNIQUE_VIOLATION = "23505";

    private final UserDAO userDAO;

    public UserServiceImpl(UserDAO userDAO)
    {
        this.userDAO = userDAO;
    }

    @Override
    public void createUser(CreateUserRequest request, StreamObserver<User> responseObserver)
    {
        if (request.getEmail().isBlank() || request.getUsername().isBlank()
                || request.getPasswordHash().isBlank() || request.getPasswordSalt().isBlank())
        {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("email, username, password_hash og password_salt skal udfyldes")
                    .asRuntimeException());
            return;
        }

        // Login accepts either a username or an email, so a username must not look like an email.
        if (request.getUsername().contains("@"))
        {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("Brugernavnet må ikke indeholde @")
                    .asRuntimeException());
            return;
        }

        try
        {
            User user = userDAO.create(request.getEmail().trim().toLowerCase(),
                    request.getUsername().trim(), request.getPasswordHash(),
                    request.getPasswordSalt());
            responseObserver.onNext(user);
            responseObserver.onCompleted();
        }
        catch (SQLException e)
        {
            if (UNIQUE_VIOLATION.equals(e.getSQLState()))
            {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("E-mailen eller brugernavnet er allerede i brug")
                        .asRuntimeException());
            }
            else
            {
                responseObserver.onError(internalError(e));
            }
        }
    }

    @Override
    public void getUserById(GetUserByIdRequest request, StreamObserver<User> responseObserver)
    {
        try
        {
            userDAO.findById(request.getId()).ifPresentOrElse(
                    user ->
                    {
                        responseObserver.onNext(user);
                        responseObserver.onCompleted();
                    },
                    () -> responseObserver.onError(Status.NOT_FOUND
                            .withDescription("Bruger findes ikke")
                            .asRuntimeException()));
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void getCredentialsById(GetUserByIdRequest request,
                                   StreamObserver<UserCredentials> responseObserver)
    {
        try
        {
            respond(userDAO.findCredentialsById(request.getId()), responseObserver);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void getCredentialsByLogin(GetCredentialsByLoginRequest request,
                                      StreamObserver<UserCredentials> responseObserver)
    {
        try
        {
            respond(userDAO.findCredentialsByLogin(request.getUsernameOrEmail().trim()),
                    responseObserver);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    private void respond(Optional<UserCredentials> credentials,
                         StreamObserver<UserCredentials> responseObserver)
    {
        credentials.ifPresentOrElse(
                found ->
                {
                    responseObserver.onNext(found);
                    responseObserver.onCompleted();
                },
                () -> responseObserver.onError(Status.NOT_FOUND
                        .withDescription("Bruger findes ikke")
                        .asRuntimeException()));
    }

    private io.grpc.StatusRuntimeException internalError(SQLException e)
    {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Databasefejl").asRuntimeException();
    }
}