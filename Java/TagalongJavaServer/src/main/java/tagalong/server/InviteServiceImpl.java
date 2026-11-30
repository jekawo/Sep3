package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.DirectInviteDAO;
import tagalong.dao.InviteLinkDAO;
import tagalong.dao.TripDAO;
import tagalong.grpc.AcceptInviteLinkRequest;
import tagalong.grpc.AnswerDirectInviteRequest;
import tagalong.grpc.CreateDirectInvitesRequest;
import tagalong.grpc.CreateDirectInvitesResponse;
import tagalong.grpc.CreateInviteLinkRequest;
import tagalong.grpc.DirectInvite;
import tagalong.grpc.InviteLink;
import tagalong.grpc.InviteServiceGrpc;
import tagalong.grpc.ListPendingInvitesRequest;
import tagalong.grpc.ListPendingInvitesResponse;
import tagalong.grpc.PendingInvite;
import tagalong.grpc.Trip;

import java.sql.SQLException;
import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.List;

public class InviteServiceImpl extends InviteServiceGrpc.InviteServiceImplBase
{
    private static final String FOREIGN_KEY_VIOLATION = "23503";
    private static final String UNIQUE_VIOLATION = "23505";
    private static final long DEFAULT_VALID_DAYS = 7;
    private static final long MAX_VALID_DAYS = 365;

    private final InviteLinkDAO inviteLinkDAO;
    private final DirectInviteDAO directInviteDAO;
    private final TripDAO tripDAO;

    public InviteServiceImpl(InviteLinkDAO inviteLinkDAO, DirectInviteDAO directInviteDAO,
                             TripDAO tripDAO)
    {
        this.inviteLinkDAO = inviteLinkDAO;
        this.directInviteDAO = directInviteDAO;
        this.tripDAO = tripDAO;
    }

    // ---- Invite links

    @Override
    public void createInviteLink(CreateInviteLinkRequest request,
                                 StreamObserver<InviteLink> responseObserver)
    {
        if (request.getToken().isBlank())
        {
            responseObserver.onError(invalid("token skal udfyldes"));
            return;
        }

        try
        {
            Instant expiresAt = expiresAt(request.getValidDays());
            checkMember(request.getTripId(), request.getRequestingUserId());

            respond(responseObserver, inviteLinkDAO.create(
                    request.getTripId(),
                    request.getRequestingUserId(),
                    request.getToken(),
                    expiresAt));
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            if (UNIQUE_VIOLATION.equals(e.getSQLState()))
            {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("Token er allerede i brug")
                        .asRuntimeException());
            }
            else
            {
                responseObserver.onError(internalError(e));
            }
        }
    }

    @Override
    public void acceptInviteLink(AcceptInviteLinkRequest request,
                                 StreamObserver<Trip> responseObserver)
    {
        if (request.getToken().isBlank())
        {
            responseObserver.onError(invalid("token skal udfyldes"));
            return;
        }

        try
        {
            InviteLink link = inviteLinkDAO.findByToken(request.getToken())
                    .orElseThrow(this::unknownInvite);
            checkNotExpired(link.getExpiresAt().getSeconds());

            tripDAO.addMember(link.getTripId(), request.getUserId());

            respond(responseObserver, tripDAO.findById(link.getTripId()).orElseThrow());
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            if (FOREIGN_KEY_VIOLATION.equals(e.getSQLState()))
            {
                responseObserver.onError(Status.NOT_FOUND
                        .withDescription("Bruger findes ikke")
                        .asRuntimeException());
            }
            else
            {
                responseObserver.onError(internalError(e));
            }
        }
    }

    // ---- Direct invites

    @Override
    public void createDirectInvites(CreateDirectInvitesRequest request,
                                    StreamObserver<CreateDirectInvitesResponse> responseObserver)
    {
        // Stored in lower case, so they can be compared with emails and usernames.
        List<String> recipients = request.getRecipientsList().stream()
                .map(recipient -> recipient.trim().toLowerCase())
                .filter(recipient -> !recipient.isEmpty())
                .distinct()
                .toList();

        if (recipients.isEmpty())
        {
            responseObserver.onError(invalid("Der skal være mindst én modtager"));
            return;
        }

        try
        {
            Instant expiresAt = expiresAt(request.getValidDays());
            checkMember(request.getTripId(), request.getRequestingUserId());

            List<DirectInvite> invites = directInviteDAO.create(
                    request.getTripId(),
                    request.getRequestingUserId(),
                    recipients,
                    expiresAt);

            respond(responseObserver,
                    CreateDirectInvitesResponse.newBuilder().addAllInvites(invites).build());
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void listPendingInvites(ListPendingInvitesRequest request,
                                   StreamObserver<ListPendingInvitesResponse> responseObserver)
    {
        try
        {
            ListPendingInvitesResponse.Builder response = ListPendingInvitesResponse.newBuilder();
            for (PendingInvite invite : directInviteDAO.findPendingForUser(request.getUserId()))
            {
                response.addInvites(invite.toBuilder()
                        .setTrip(tripDAO.findById(invite.getTrip().getId()).orElseThrow()));
            }

            respond(responseObserver, response.build());
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void acceptDirectInvite(AnswerDirectInviteRequest request,
                                   StreamObserver<Trip> responseObserver)
    {
        try
        {
            // The same answer for an unknown invite and someone else's invite.
            DirectInvite invite = directInviteDAO
                    .findUnanswered(request.getInviteId(), request.getUserId())
                    .orElseThrow(this::unknownInvite);
            checkNotExpired(invite.getExpiresAt().getSeconds());

            directInviteDAO.accept(invite.getTripId(), request.getUserId());

            respond(responseObserver, tripDAO.findById(invite.getTripId()).orElseThrow());
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void declineDirectInvite(AnswerDirectInviteRequest request,
                                    StreamObserver<Empty> responseObserver)
    {
        try
        {
            if (!directInviteDAO.decline(request.getInviteId(), request.getUserId()))
            {
                responseObserver.onError(unknownInvite());
                return;
            }

            respond(responseObserver, Empty.getDefaultInstance());
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    // ---- Shared

    private <T> void respond(StreamObserver<T> responseObserver, T response)
    {
        responseObserver.onNext(response);
        responseObserver.onCompleted();
    }

    // 0 means the caller did not choose, so the default is used.
    private Instant expiresAt(long requestedDays)
    {
        long validDays = requestedDays == 0 ? DEFAULT_VALID_DAYS : requestedDays;

        if (validDays < 0 || validDays > MAX_VALID_DAYS)
        {
            throw invalid("valid_days skal være mellem 1 og " + MAX_VALID_DAYS);
        }
        return Instant.now().plus(validDays, ChronoUnit.DAYS);
    }

    private void checkNotExpired(long expiresAtSeconds)
    {
        if (expiresAtSeconds < Instant.now().getEpochSecond())
        {
            throw Status.FAILED_PRECONDITION
                    .withDescription("Invitationen er udløbet")
                    .asRuntimeException();
        }
    }

    private void checkMember(long tripId, long userId) throws SQLException
    {
        if (tripDAO.findById(tripId).isEmpty())
        {
            throw Status.NOT_FOUND.withDescription("Rejsen findes ikke").asRuntimeException();
        }
        if (!tripDAO.isMember(tripId, userId))
        {
            throw Status.PERMISSION_DENIED
                    .withDescription("Du er ikke medlem af denne rejse")
                    .asRuntimeException();
        }
    }

    private StatusRuntimeException unknownInvite()
    {
        return Status.NOT_FOUND.withDescription("Invitationen findes ikke").asRuntimeException();
    }

    private StatusRuntimeException invalid(String message)
    {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    private StatusRuntimeException internalError(SQLException e)
    {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Databasefejl").asRuntimeException();
    }
}
