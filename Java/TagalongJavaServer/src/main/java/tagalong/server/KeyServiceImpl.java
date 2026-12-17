package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.KeyDAO;
import tagalong.grpc.*;

import java.sql.SQLException;

/** gRPC service for wrapped keys. It only stores and returns them. */
public class KeyServiceImpl extends KeyServiceGrpc.KeyServiceImplBase
{
    private final KeyDAO keyDAO;

    public KeyServiceImpl(KeyDAO keyDAO)
    {
        this.keyDAO = keyDAO;
    }

    @Override
    public void getUserKeys(UserKeysRequest request, StreamObserver<UserKeys> responseObserver)
    {
        handle(responseObserver, () -> userKeys(request.getUserId()));
    }

    @Override
    public void setUserKeysIfNone(SetUserKeysRequest request, StreamObserver<UserKeys> responseObserver)
    {
        handle(responseObserver, () ->
        {
            UserKeys keys = request.getKeys();
            if (keys.getPublicKey().isEmpty() || keys.getWrappedPrivateKey().isEmpty()
                    || keys.getKeySalt().isEmpty() || keys.getRecoveryWrappedPrivateKey().isEmpty())
            {
                throw Status.INVALID_ARGUMENT.withDescription("All keys must be filled in").asRuntimeException();
            }

            keyDAO.setUserKeysIfNone(request.getUserId(), keys);
            return userKeys(request.getUserId());
        });
    }

    @Override
    public void getTripKey(TripKeyRequest request, StreamObserver<TripKey> responseObserver)
    {
        handle(responseObserver, () -> keyDAO.findTripKey(request.getTripId(), request.getUserId())
                .orElseThrow(() -> Status.NOT_FOUND.withDescription("No key for this trip").asRuntimeException()));
    }

    @Override
    public void listTripKeyRecipients(ListTripKeyRecipientsRequest request,
                                      StreamObserver<ListTripKeyRecipientsResponse> responseObserver)
    {
        handle(responseObserver, () -> ListTripKeyRecipientsResponse.newBuilder()
                .addAllRecipients(keyDAO.findRecipients(request.getTripId()))
                .build());
    }

    @Override
    public void createTripKeys(CreateTripKeysRequest request,
                               StreamObserver<CreateTripKeysResponse> responseObserver)
    {
        handle(responseObserver, () ->
        {
            if (request.getKeysList().stream().anyMatch(key -> key.getTripId() != request.getTripId()))
            {
                throw Status.INVALID_ARGUMENT.withDescription("All keys must belong to the trip")
                        .asRuntimeException();
            }

            return CreateTripKeysResponse.newBuilder()
                    .setCreated(keyDAO.createTripKeys(request.getTripId(), request.getKeysList()))
                    .build();
        });
    }

    @Override
    public void saveTripKeys(SaveTripKeysRequest request, StreamObserver<Empty> responseObserver)
    {
        handle(responseObserver, () ->
        {
            // Only someone who has the trip's key can hand out copies of it.
            for (long tripId : request.getKeysList().stream().map(TripKey::getTripId).distinct().toList())
            {
                if (keyDAO.findTripKey(tripId, request.getRequestingUserId()).isEmpty())
                {
                    throw Status.PERMISSION_DENIED.withDescription("No key for this trip").asRuntimeException();
                }
            }

            keyDAO.saveTripKeys(request.getKeysList());
            return Empty.getDefaultInstance();
        });
    }

    @Override
    public void listServerWrappedTripKeys(UserKeysRequest request,
                                          StreamObserver<ListTripKeysResponse> responseObserver)
    {
        handle(responseObserver, () -> ListTripKeysResponse.newBuilder()
                .addAllKeys(keyDAO.findServerWrapped(request.getUserId()))
                .build());
    }

    @Override
    public void replaceServerWrappedTripKey(TripKey request, StreamObserver<Empty> responseObserver)
    {
        handle(responseObserver, () ->
        {
            keyDAO.replaceServerWrapped(request);
            return Empty.getDefaultInstance();
        });
    }

    /** Returns a user's keys. */
    private UserKeys userKeys(long userId) throws SQLException
    {
        return keyDAO.findUserKeys(userId).orElseThrow(() ->
                Status.NOT_FOUND.withDescription("The user does not exist").asRuntimeException());
    }

    /** The body of one call. */
    private interface Call<T>
    {
        T run() throws SQLException;
    }

    /** Runs a call and turns database errors into gRPC errors. */
    private <T> void handle(StreamObserver<T> responseObserver, Call<T> call)
    {
        try
        {
            responseObserver.onNext(call.run());
            responseObserver.onCompleted();
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            e.printStackTrace();
            responseObserver.onError(Status.INTERNAL.withDescription("Database error").asRuntimeException());
        }
    }
}
