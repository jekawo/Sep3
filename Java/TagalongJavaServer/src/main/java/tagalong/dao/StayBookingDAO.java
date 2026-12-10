package tagalong.dao;

import tagalong.grpc.CreateStayBookingRequest;
import tagalong.grpc.StayBooking;
import tagalong.grpc.UpdateStayBookingRequest;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface StayBookingDAO
{
  StayBooking create(CreateStayBookingRequest request) throws SQLException;
  Optional<StayBooking> findById(long bookingId, long userId) throws SQLException;
  List<StayBooking> findByTrip(long tripId, long userId) throws SQLException;
  Optional<StayBooking> update(UpdateStayBookingRequest request, long userId) throws SQLException;
  boolean delete(long bookingId, long userId) throws SQLException;
}