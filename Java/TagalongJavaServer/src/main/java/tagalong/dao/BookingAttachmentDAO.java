package tagalong.dao;

import tagalong.grpc.AttachmentBookingType;
import tagalong.grpc.BookingAttachment;
import tagalong.grpc.CreateAttachmentRequest;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface BookingAttachmentDAO
{
  boolean canUpload(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId
  ) throws SQLException;

  // The trip the booking belongs to.
  long findTripId(
      long bookingId,
      AttachmentBookingType bookingType
  ) throws SQLException;

  BookingAttachment create(
      CreateAttachmentRequest request
  ) throws SQLException;

  List<BookingAttachment> findByBooking(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId
  ) throws SQLException;

  Optional<BookingAttachment> findById(
      long attachmentId,
      long bookingId,
      AttachmentBookingType bookingType,
      long userId
  ) throws SQLException;

  // Deletes an attachment owned by an authorized booking creator.
  Optional<String> delete(
      long attachmentId,
      long bookingId,
      AttachmentBookingType bookingType,
      long userId
  ) throws SQLException;


}