package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.StayBookingDAO;
import tagalong.grpc.*;

import java.sql.SQLException;
import java.time.DateTimeException;

/** gRPC service for accommodation bookings. */
public class StayBookingServiceImpl
    extends StayBookingServiceGrpc.StayBookingServiceImplBase
{
  private static final String NOT_FOUND_MESSAGE = "The stay does not exist";

  private final StayBookingDAO stayBookingDAO;
  private final TripAccess tripAccess;

  public StayBookingServiceImpl(StayBookingDAO stayBookingDAO,
      TripAccess tripAccess)
  {
    this.stayBookingDAO = stayBookingDAO;
    this.tripAccess = tripAccess;
  }

  @Override public void listStayBookings(ListStayBookingsRequest request,
      StreamObserver<ListStayBookingsResponse> responseObserver)
  {
    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      ListStayBookingsResponse.Builder response =
          ListStayBookingsResponse.newBuilder()
              .addAllStayBookings(stayBookingDAO.findByTrip(
                  request.getTripId(),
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

  @Override public void createStayBooking(CreateStayBookingRequest request,
      StreamObserver<StayBooking> responseObserver)
  {
    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      StayBooking stayBooking = stayBookingDAO.create(request);

      responseObserver.onNext(stayBooking);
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
          .withDescription("Invalid stay booking: " + e.getMessage())
          .asRuntimeException());
    }
  }

  @Override public void getStayBooking(GetStayBookingRequest request,
      StreamObserver<StayBooking> responseObserver)
  {
    try
    {
      StayBooking stayBooking = stayBookingDAO.findById(
              request.getBookingId(), request.getRequestingUserId())
          .orElseThrow(() -> Status.NOT_FOUND
              .withDescription(NOT_FOUND_MESSAGE)
              .asRuntimeException());

      tripAccess.checkMember(stayBooking.getTripId(),
          request.getRequestingUserId());

      responseObserver.onNext(stayBooking);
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

  @Override public void updateStayBooking(UpdateStayBookingRequest request,
      StreamObserver<StayBooking> responseObserver)
  {
    try
    {
      StayBooking stayBooking = stayBookingDAO.findById(
              request.getBookingId(), request.getRequestingUserId())
          .orElseThrow(() -> Status.NOT_FOUND
              .withDescription(NOT_FOUND_MESSAGE)
              .asRuntimeException());

      checkCanEdit(stayBooking, request.getRequestingUserId());

      StayBooking updated = stayBookingDAO.update(request,
              request.getRequestingUserId())
          .orElseThrow(() -> Status.NOT_FOUND
              .withDescription(NOT_FOUND_MESSAGE)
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
          .withDescription("Invalid stay booking: " + e.getMessage())
          .asRuntimeException());
    }
  }

  @Override public void deleteStayBooking(DeleteStayBookingRequest request,
      StreamObserver<Empty> responseObserver)
  {
    try
    {
      StayBooking stayBooking = stayBookingDAO.findById(
              request.getBookingId(), request.getRequestingUserId())
          .orElseThrow(() -> Status.NOT_FOUND
              .withDescription(NOT_FOUND_MESSAGE)
              .asRuntimeException());

      checkCanEdit(stayBooking, request.getRequestingUserId());

      if (!stayBookingDAO.delete(request.getBookingId(),
          request.getRequestingUserId()))
      {
        throw Status.NOT_FOUND
            .withDescription(NOT_FOUND_MESSAGE)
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
  private void checkCanEdit(StayBooking booking, long userId)
      throws SQLException
  {
    tripAccess.checkMember(booking.getTripId(), userId);

    if (!EditRules.canEdit(userId, booking.getCreatedBy(), booking.getCreatedByDeleted()))
    {
      throw Status.PERMISSION_DENIED
          .withDescription("You do not have access to edit the stay")
          .asRuntimeException();
    }
  }

  /** An INTERNAL error for a database failure. */
  private StatusRuntimeException internalError(SQLException e)
  {
    e.printStackTrace();

    return Status.INTERNAL
        .withDescription("Database error")
        .asRuntimeException();
  }
}