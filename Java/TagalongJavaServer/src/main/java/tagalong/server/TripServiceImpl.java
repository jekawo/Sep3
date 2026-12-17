package tagalong.server;

import com.google.protobuf.Empty;
import tagalong.grpc.DeleteTripRequest;
import tagalong.grpc.DeleteTripResult;
import tagalong.grpc.UpdateTripRequest;
import tagalong.grpc.CreateTripRequest;
import tagalong.grpc.SetMemberBudgetRequest;
import tagalong.grpc.GetTripRequest;
import tagalong.grpc.ListMembersRequest;
import tagalong.grpc.ListMembersResponse;
import tagalong.grpc.ListTripsForUserRequest;
import tagalong.grpc.ListTripsResponse;
import tagalong.grpc.Trip;
import tagalong.grpc.TripServiceGrpc;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.TripDAO;

import java.sql.SQLException;
import java.util.List;
import java.time.LocalDate;
import java.time.format.DateTimeParseException;

/** gRPC service for trips and memberships. */
public class TripServiceImpl extends TripServiceGrpc.TripServiceImplBase
{
    private static final String FOREIGN_KEY_VIOLATION = "23503";

    private final TripDAO tripDAO;

    public TripServiceImpl(TripDAO tripDAO)
    {
        this.tripDAO = tripDAO;
    }

    @Override
    public void createTrip(CreateTripRequest request, StreamObserver<Trip> responseObserver)
    {
        String problem = validate(request.getTitle(), request.hasBudget() ? request.getBudget() : null,
                request.getStartDate(), request.getEndDate());
        if (problem != null)
        {
            responseObserver.onError(invalid(problem));
            return;
        }

        try
        {
            Trip trip = tripDAO.create(request.getRequestingUserId(),
                    request.getTitle().trim(), request.getDestination().trim(),
                    request.getStartDate(), request.getEndDate(), request.getDescription(),
                    request.hasBudget() ? request.getBudget() : null);
            responseObserver.onNext(trip);
            responseObserver.onCompleted();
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
    public void getTrip(GetTripRequest request, StreamObserver<Trip> responseObserver)
    {
        try
        {
            checkMember(request.getTripId(), request.getRequestingUserId());
            Trip trip = tripDAO.findById(request.getTripId()).orElseThrow();
            responseObserver.onNext(trip);
            responseObserver.onCompleted();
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
    public void listTripsForUser(ListTripsForUserRequest request,
                                 StreamObserver<ListTripsResponse> responseObserver)
    {
        try
        {
            responseObserver.onNext(ListTripsResponse.newBuilder()
                    .addAllTrips(tripDAO.findByUser(request.getRequestingUserId()))
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void listMembers(ListMembersRequest request,
                            StreamObserver<ListMembersResponse> responseObserver)
    {
        try
        {
            checkMember(request.getTripId(), request.getRequestingUserId());
            responseObserver.onNext(ListMembersResponse.newBuilder()
                    .addAllMembers(tripDAO.findMembers(request.getTripId()))
                    .build());
            responseObserver.onCompleted();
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
    public void setMemberBudget(SetMemberBudgetRequest request, StreamObserver<Empty> responseObserver)
    {
        if (request.hasBudget() && request.getBudget() < 0)
        {
            responseObserver.onError(invalid("The budget cannot be negative"));
            return;
        }

        try
        {
            checkMember(request.getTripId(), request.getRequestingUserId());
            tripDAO.setMemberBudget(request.getTripId(), request.getRequestingUserId(),
                    request.hasBudget() ? request.getBudget() : null);
            responseObserver.onNext(Empty.getDefaultInstance());
            responseObserver.onCompleted();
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
    public void updateTrip(UpdateTripRequest request, StreamObserver<Trip> responseObserver)
    {
        String problem = validate(request.getTitle(), request.hasBudget() ? request.getBudget() : null,
                request.getStartDate(), request.getEndDate());
        if (problem != null)
        {
            responseObserver.onError(invalid(problem));
            return;
        }

        try
        {
            checkMember(request.getTripId(), request.getRequestingUserId());
            responseObserver.onNext(tripDAO.update(request.getTripId(), request.getTitle().trim(),
                    request.getDestination().trim(), request.getStartDate(), request.getEndDate(),
                    request.hasBudget() ? request.getBudget() : null));
            responseObserver.onCompleted();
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
    public void deleteTrip(DeleteTripRequest request, StreamObserver<DeleteTripResult> responseObserver)
    {
        try
        {
            checkMember(request.getTripId(), request.getRequestingUserId());
            Trip trip = tripDAO.findById(request.getTripId()).orElseThrow();
            if (trip.getCreatedBy() != request.getRequestingUserId())
            {
                responseObserver.onError(Status.PERMISSION_DENIED
                        .withDescription("Only the organizer can delete the trip")
                        .asRuntimeException());
                return;
            }

            List<String> storedFileNames = tripDAO.delete(request.getTripId());
            responseObserver.onNext(DeleteTripResult.newBuilder().addAllStoredFileNames(storedFileNames).build());
            responseObserver.onCompleted();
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

    /** Rejects callers who are not members of the trip. */
    private void checkMember(long tripId, long userId) throws SQLException
    {
        new TripAccess(tripDAO).checkMember(tripId, userId);
    }

    /** Returns what is wrong with a trip's details, or null when they are fine. */
    private String validate(String title, Double budget, String startDate, String endDate)
    {
        if (title.isBlank())
        {
            return "Title must be filled in";
        }

        if (budget != null && budget < 0)
        {
            return "The budget cannot be negative";
        }

        try
        {
            LocalDate start = parseDate(startDate);
            LocalDate end = parseDate(endDate);
            if (start != null && end != null && end.isBefore(start))
            {
                return "End date cannot be before start date";
            }
        }
        catch (DateTimeParseException e)
        {
            return "Dates must have the format yyyy-MM-dd";
        }

        return null;
    }

    /** Parses a date, or returns null when none was given. */
    private LocalDate parseDate(String value)
    {
        return value.isBlank() ? null : LocalDate.parse(value);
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