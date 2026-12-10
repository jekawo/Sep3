package tagalong.server;

import com.google.protobuf.Empty;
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
import java.time.LocalDate;
import java.time.format.DateTimeParseException;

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
        if (request.getTitle().isBlank())
        {
            responseObserver.onError(invalid("Title must be filled in"));
            return;
        }

        if (request.hasBudget() && request.getBudget() < 0)
        {
            responseObserver.onError(invalid("The budget cannot be negative"));
            return;
        }

        LocalDate start;
        LocalDate end;
        try
        {
            start = parseDate(request.getStartDate());
            end = parseDate(request.getEndDate());
        }
        catch (DateTimeParseException e)
        {
            responseObserver.onError(invalid("Dates must have the format yyyy-MM-dd"));
            return;
        }

        if (start != null && end != null && end.isBefore(start))
        {
            responseObserver.onError(invalid("End date cannot be before start date"));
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

    private void checkMember(long tripId, long userId) throws SQLException
    {
        new TripAccess(tripDAO).checkMember(tripId, userId);
    }

    private LocalDate parseDate(String value)
    {
        return value.isBlank() ? null : LocalDate.parse(value);
    }

    private StatusRuntimeException invalid(String message)
    {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    private StatusRuntimeException internalError(SQLException e)
    {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Database error").asRuntimeException();
    }
}