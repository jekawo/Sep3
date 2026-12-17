package tagalong.dao;

import tagalong.grpc.CreateTravelBookingRequest;
import tagalong.grpc.TravelBooking;
import tagalong.grpc.UpdateTravelBookingRequest;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

/** Storage of travel bookings and their travellers. */
public interface TravelBookingDAO
{
  // The request must already be validated (date, kind, transport, travellers are trip members).
  // The DAO saves what is given and doesn't check it.
  //
  // A user can see a booking they travel on or created themselves, but only the creator can
  // change or delete it. The methods with a userId apply these rules in SQL.
  TravelBooking create(CreateTravelBookingRequest request) throws SQLException;

  /** Finds a booking the user has access to. */
  Optional<TravelBooking> findById(long bookingId, long userId) throws SQLException;

  /** Lists a trip's travel bookings. */
  List<TravelBooking> findByTrip(long tripId, long userId) throws SQLException;

  // Empty when the booking doesn't exist or the user didn't create it.
  Optional<TravelBooking> update(UpdateTravelBookingRequest request, long userId) throws SQLException;

  // false when the booking doesn't exist or the user didn't create it.
  boolean delete(long bookingId, long userId) throws SQLException;
}
