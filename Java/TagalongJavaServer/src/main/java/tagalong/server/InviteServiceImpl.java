package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.DirectInviteDAO;
import tagalong.dao.InviteLinkDAO;
import tagalong.dao.TripDAO;
import tagalong.dao.UserDAO;
import tagalong.grpc.UserCredentials;
import tagalong.grpc.AcceptInviteLinkRequest;
import tagalong.grpc.AnswerDirectInviteRequest;
import tagalong.grpc.CreateDirectInvitesRequest;
import tagalong.grpc.CreateDirectInvitesResponse;
import tagalong.grpc.CreateInviteLinkRequest;
import tagalong.grpc.DirectInvite;
import tagalong.grpc.GetInviteLinkRequest;
import tagalong.grpc.InviteLink;
import tagalong.grpc.InviteServiceGrpc;
import tagalong.grpc.ListPendingInvitesRequest;
import tagalong.grpc.ListPendingInvitesResponse;
import tagalong.grpc.PendingInvite;
import tagalong.grpc.Trip;

import java.sql.SQLException;
import java.time.Instant;
import java.time.LocalDate;
import java.time.ZoneOffset;
import java.time.temporal.ChronoUnit;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** gRPC service for invite links and direct invites, including the rules for who may be invited. */
public class InviteServiceImpl extends InviteServiceGrpc.InviteServiceImplBase
{
    private static final String FOREIGN_KEY_VIOLATION = "23503";
    private static final String UNIQUE_VIOLATION = "23505";
    private static final long DEFAULT_VALID_DAYS = 7;
    private static final long MAX_VALID_DAYS = 365;

    private final InviteLinkDAO inviteLinkDAO;
    private final DirectInviteDAO directInviteDAO;
    private final TripDAO tripDAO;
    private final UserDAO userDAO;

    public InviteServiceImpl(InviteLinkDAO inviteLinkDAO, DirectInviteDAO directInviteDAO,
                             TripDAO tripDAO, UserDAO userDAO)
    {
        this.inviteLinkDAO = inviteLinkDAO;
        this.directInviteDAO = directInviteDAO;
        this.tripDAO = tripDAO;
        this.userDAO = userDAO;
    }

    // ---- Invite links

    @Override
    public void createInviteLink(CreateInviteLinkRequest request,
                                 StreamObserver<InviteLink> responseObserver)
    {
        if (request.getToken().isBlank())
        {
            responseObserver.onError(invalid("Token must be filled in"));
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
                    expiresAt,
                    request.getWrappedTripKey()));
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
                        .withDescription("Token is already in use")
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
            responseObserver.onError(invalid("Token must be filled in"));
            return;
        }

        try
        {
            InviteLink link = inviteLinkDAO.findByToken(request.getToken())
                    .orElseThrow(this::unknownInvite);
            checkNotExpired(link.getExpiresAt().getSeconds());

            inviteLinkDAO.join(link.getTripId(), request.getUserId(), request.getWrappedTripKey());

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
    public void getInviteLink(GetInviteLinkRequest request, StreamObserver<InviteLink> responseObserver)
    {
        try
        {
            InviteLink link = inviteLinkDAO.findByToken(request.getToken())
                    .orElseThrow(this::unknownInvite);
            checkNotExpired(link.getExpiresAt().getSeconds());

            respond(responseObserver, link);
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
            responseObserver.onError(invalid("There must be at least one recipient"));
            return;
        }

        try
        {
            // Also rejects a valid_days out of range, which is only used for trips without an end date.
            Instant defaultExpiry = expiresAt(request.getValidDays());
            checkMember(request.getTripId(), request.getRequestingUserId());

            Instant expiresAt = directInviteExpiry(request.getTripId(), defaultExpiry);
            List<String> invitable = checkInvitable(request.getTripId(), recipients);

            List<DirectInvite> invites = directInviteDAO.create(
                    request.getTripId(),
                    request.getRequestingUserId(),
                    invitable,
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
            List<PendingInvite> invites = directInviteDAO.findPendingForUser(request.getUserId());

            // All the invited-to trips with one lookup, instead of one per invite.
            Map<Long, Trip> trips = new HashMap<>();
            for (Trip trip : tripDAO.findByIds(invites.stream().map(i -> i.getTrip().getId()).toList()))
            {
                trips.put(trip.getId(), trip);
            }

            ListPendingInvitesResponse.Builder response = ListPendingInvitesResponse.newBuilder();
            for (PendingInvite invite : invites)
            {
                // A trip deleted after the invites were read is left out instead of failing the list.
                Trip trip = trips.get(invite.getTrip().getId());
                if (trip != null)
                {
                    response.addInvites(invite.toBuilder().setTrip(trip));
                }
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

    /** Sends one response and completes the call. */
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
            throw invalid("valid_days must be between 1 and " + MAX_VALID_DAYS);
        }
        return Instant.now().plus(validDays, ChronoUnit.DAYS);
    }

    // A direct invite is open until the trip is over: the end of its last day (UTC).
    // A trip without an end date is never over, so those invites use the normal number of days.
    private Instant directInviteExpiry(long tripId, Instant withoutEndDate) throws SQLException
    {
        String endDate = tripDAO.findById(tripId).orElseThrow().getEndDate();
        if (endDate.isEmpty())
        {
            return withoutEndDate;
        }

        Instant tripOver = LocalDate.parse(endDate).plusDays(1).atStartOfDay(ZoneOffset.UTC).toInstant();
        if (!tripOver.isAfter(Instant.now()))
        {
            throw Status.FAILED_PRECONDITION
                    .withDescription("The trip has ended, so nobody can be invited to it")
                    .asRuntimeException();
        }
        return tripOver;
    }

    // Direct invites go to people who are on the platform, are not on the trip and have no open
    // invite to it. Returns one recipient per person, so inviting someone by both username and
    // email gives them one invite. Nothing is sent if any recipient breaks a rule.
    private List<String> checkInvitable(long tripId, List<String> recipients) throws SQLException
    {
        Map<Long, String> people = new LinkedHashMap<>();
        List<String> unknown = new ArrayList<>();
        for (String recipient : recipients)
        {
            Optional<UserCredentials> user = userDAO.findCredentialsByLogin(recipient);
            if (user.isPresent())
            {
                people.putIfAbsent(user.get().getUser().getId(), recipient);
            }
            else
            {
                unknown.add(recipient);
            }
        }

        if (!unknown.isEmpty())
        {
            throw Status.NOT_FOUND
                    .withDescription("Person not found: " + String.join(", ", unknown))
                    .asRuntimeException();
        }

        for (Map.Entry<Long, String> person : people.entrySet())
        {
            if (tripDAO.isMember(tripId, person.getKey()))
            {
                throw alreadyExists(person.getValue() + " is already on the trip");
            }
            if (directInviteDAO.hasOpenInvite(tripId, person.getKey()))
            {
                throw alreadyExists(person.getValue() + " has already been invited");
            }
        }

        return List.copyOf(people.values());
    }

    /** An ALREADY_EXISTS error with the message. */
    private StatusRuntimeException alreadyExists(String message)
    {
        return Status.ALREADY_EXISTS.withDescription(message).asRuntimeException();
    }

    /** Rejects an invite that has expired. */
    private void checkNotExpired(long expiresAtSeconds)
    {
        if (expiresAtSeconds < Instant.now().getEpochSecond())
        {
            throw Status.FAILED_PRECONDITION
                    .withDescription("The invitation has expired")
                    .asRuntimeException();
        }
    }

    /** Rejects callers who are not members of the trip. */
    private void checkMember(long tripId, long userId) throws SQLException
    {
        new TripAccess(tripDAO).checkMember(tripId, userId);
    }

    /** A NOT_FOUND error for an unknown invite. */
    private StatusRuntimeException unknownInvite()
    {
        return Status.NOT_FOUND.withDescription("The invitation does not exist").asRuntimeException();
    }

    /** An INVALID_ARGUMENT error with the message. */
    private StatusRuntimeException invalid(String message)
    {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    /** An INTERNAL error for a database failure. */
    private StatusRuntimeException internalError(SQLException e)
    {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Database error").asRuntimeException();
    }
}
