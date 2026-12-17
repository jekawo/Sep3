package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.RefreshTokenDAO;
import tagalong.grpc.CreateRefreshTokenRequest;
import tagalong.grpc.DeleteRefreshTokensForUserRequest;
import tagalong.grpc.MarkRefreshTokenUsedResponse;
import tagalong.grpc.RefreshToken;
import tagalong.grpc.RefreshTokenHashRequest;
import tagalong.grpc.RefreshTokenServiceGrpc;

import java.sql.SQLException;
import java.time.Instant;

/** gRPC service for refresh tokens. */
public class RefreshTokenServiceImpl extends RefreshTokenServiceGrpc.RefreshTokenServiceImplBase
{
    private static final String FOREIGN_KEY_VIOLATION = "23503";

    private final RefreshTokenDAO refreshTokenDAO;

    public RefreshTokenServiceImpl(RefreshTokenDAO refreshTokenDAO)
    {
        this.refreshTokenDAO = refreshTokenDAO;
    }

    @Override
    public void createRefreshToken(CreateRefreshTokenRequest request,
                                   StreamObserver<Empty> responseObserver)
    {
        if (request.getTokenHash().isBlank() || !request.hasExpiresAt())
        {
            responseObserver.onError(Status.INVALID_ARGUMENT
                    .withDescription("token_hash and expires_at must be filled in")
                    .asRuntimeException());
            return;
        }

        try
        {
            refreshTokenDAO.create(request.getUserId(), request.getTokenHash(),
                    Instant.ofEpochSecond(request.getExpiresAt().getSeconds(),
                            request.getExpiresAt().getNanos()),
                    request.getWrappedPrivateKey());
            done(responseObserver);
        }
        catch (SQLException e)
        {
            if (FOREIGN_KEY_VIOLATION.equals(e.getSQLState()))
            {
                responseObserver.onError(Status.NOT_FOUND
                        .withDescription("The user does not exist")
                        .asRuntimeException());
            }
            else
            {
                responseObserver.onError(internalError(e));
            }
        }
    }

    @Override
    public void getRefreshToken(RefreshTokenHashRequest request,
                                StreamObserver<RefreshToken> responseObserver)
    {
        try
        {
            refreshTokenDAO.findByHash(request.getTokenHash()).ifPresentOrElse(
                    token ->
                    {
                        responseObserver.onNext(token);
                        responseObserver.onCompleted();
                    },
                    () -> responseObserver.onError(Status.NOT_FOUND
                            .withDescription("The token does not exist")
                            .asRuntimeException()));
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void markRefreshTokenUsed(RefreshTokenHashRequest request,
                                     StreamObserver<MarkRefreshTokenUsedResponse> responseObserver)
    {
        try
        {
            responseObserver.onNext(MarkRefreshTokenUsedResponse.newBuilder()
                    .setMarked(refreshTokenDAO.markUsed(request.getTokenHash()))
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void deleteRefreshToken(RefreshTokenHashRequest request,
                                   StreamObserver<Empty> responseObserver)
    {
        try
        {
            refreshTokenDAO.delete(request.getTokenHash());
            done(responseObserver);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void deleteRefreshTokensForUser(DeleteRefreshTokensForUserRequest request,
                                           StreamObserver<Empty> responseObserver)
    {
        try
        {
            refreshTokenDAO.deleteForUser(request.getUserId());
            done(responseObserver);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    /** Completes a call that returns nothing. */
    private void done(StreamObserver<Empty> responseObserver)
    {
        responseObserver.onNext(Empty.getDefaultInstance());
        responseObserver.onCompleted();
    }

    /** An INTERNAL error for a database failure. */
    private StatusRuntimeException internalError(SQLException e)
    {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Database error").asRuntimeException();
    }
}
