package tagalong.dao;

import tagalong.grpc.CreateStayBookingRequest;
import tagalong.grpc.StayBooking;
import tagalong.grpc.UpdateStayBookingRequest;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

/** Storage of accommodation bookings and their guests. */
public interface StayBookingDAO
{
  /** Stores a new stay with its guests. */
  StayBooking create(CreateStayBookingRequest request) throws SQLException;
  /** Finds a stay the user has access to. */
  Optional<StayBooking> findById(long bookingId, long userId) throws SQLException;
  /** Lists a trip's stays. */
  List<StayBooking> findByTrip(long tripId, long userId) throws SQLException;
  /** Saves changes to a stay. */
  Optional<StayBooking> update(UpdateStayBookingRequest request, long userId) throws SQLException;
  /** Deletes a stay. Returns false if nothing was deleted. */
  boolean delete(long bookingId, long userId) throws SQLException;
}