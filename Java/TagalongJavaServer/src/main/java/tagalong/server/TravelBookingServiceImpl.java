package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.TravelBookingDAO;
import tagalong.grpc.*;

import java.sql.SQLException;
import java.time.DateTimeException;

// Data tier: the WebApi validates the booking before it gets here.
// This service only checks trip membership and who may edit, and saves or loads.
public class TravelBookingServiceImpl
    extends TravelBookingServiceGrpc.TravelBookingServiceImplBase
{
  private static final String NOT_FOUND_MESSAGE = "The travel does not exist";

  private final TravelBookingDAO travelBookingDAO;
  private final TripAccess tripAccess;

  public TravelBookingServiceImpl(TravelBookingDAO travelBookingDAO,
      TripAccess tripAccess)
  {
    this.travelBookingDAO = travelBookingDAO;
    this.tripAccess = tripAccess;
  }

  @Override public void listTravelBookings(ListTravelBookingsRequest request,
      StreamObserver<ListTravelBookingsResponse> responseObserver)
  {
    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      ListTravelBookingsResponse.Builder response = ListTravelBookingsResponse.newBuilder()
          .addAllTravelBookings(travelBookingDAO.findByTrip(request.getTripId(),
              request.getRequestingUserId()));

      responseObserver.onNext(response.build());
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

  @Override public void createTravelBooking(CreateTravelBookingRequest request,
      StreamObserver<TravelBooking> responseObserver)
  {
    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      TravelBooking travelBooking = travelBookingDAO.create(request);

      responseObserver.onNext(travelBooking);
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
    // kind or transport not set (IllegalArgumentException), or a date/time in the wrong format.
    catch (IllegalArgumentException | DateTimeException e)
    {
      responseObserver.onError(Status.INVALID_ARGUMENT
          .withDescription("Invalid travel booking: " + e.getMessage())
          .asRuntimeException());
    }
  }

  @Override public void getTravelBooking(GetTravelBookingRequest request,
      StreamObserver<TravelBooking> responseObserver)
  {
    try
    {
      TravelBooking travelBooking = travelBookingDAO.findById(
          request.getBookingId(), request.getRequestingUserId()).orElseThrow(
          () -> Status.NOT_FOUND.withDescription(
                  NOT_FOUND_MESSAGE)
              .asRuntimeException());

      tripAccess.checkMember(travelBooking.getTripId(),
          request.getRequestingUserId());

      responseObserver.onNext(travelBooking);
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

  @Override public void updateTravelBooking(UpdateTravelBookingRequest request,
      StreamObserver<TravelBooking> responseObserver)
  {
    try
    {
      TravelBooking travelBooking = travelBookingDAO.findById(
          request.getBookingId(), request.getRequestingUserId()).orElseThrow(
          () -> Status.NOT_FOUND.withDescription(
                  NOT_FOUND_MESSAGE)
              .asRuntimeException());

      checkCanEdit(travelBooking, request.getRequestingUserId());

      // Empty only if it was deleted between the two calls
      TravelBooking updated = travelBookingDAO.update(request,
          request.getRequestingUserId()).orElseThrow(
          () -> Status.NOT_FOUND.withDescription(
                  NOT_FOUND_MESSAGE)
              .asRuntimeException());

      responseObserver.onNext(updated);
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
    catch (IllegalArgumentException | DateTimeException e)
    {
      responseObserver.onError(Status.INVALID_ARGUMENT
          .withDescription("Invalid travel booking: " + e.getMessage())
          .asRuntimeException());
    }
  }

  @Override public void deleteTravelBooking(DeleteTravelBookingRequest request,
      StreamObserver<Empty> responseObserver)
  {
    try
    {
      TravelBooking travelBooking = travelBookingDAO.findById(
          request.getBookingId(), request.getRequestingUserId()).orElseThrow(
          () -> Status.NOT_FOUND.withDescription(NOT_FOUND_MESSAGE)
              .asRuntimeException());

      checkCanEdit(travelBooking, request.getRequestingUserId());

      if (!travelBookingDAO.delete(request.getBookingId(), request.getRequestingUserId()))
      {
        throw Status.NOT_FOUND.withDescription(NOT_FOUND_MESSAGE)
            .asRuntimeException();
      }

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

  /** Rejects the request unless the user may change the booking. */
  private void checkCanEdit(TravelBooking booking, long userId)
      throws SQLException
  {
    tripAccess.checkMember(booking.getTripId(), userId);

    if (!EditRules.canEdit(userId, booking.getCreatedBy(), booking.getCreatedByDeleted()))
    {
      throw Status.PERMISSION_DENIED
          .withDescription("You do not have access to edit the travel")
          .asRuntimeException();
    }
  }

  /** An INTERNAL error for a database failure. */
  private StatusRuntimeException internalError(SQLException e)
  {
    e.printStackTrace();
    return Status.INTERNAL.withDescription("Database error")
        .asRuntimeException();
  }
}
