package tagalong.dao;

import tagalong.grpc.AttachmentBookingType;
import tagalong.grpc.BookingAttachment;
import tagalong.grpc.CreateAttachmentRequest;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

/** Storage of the metadata of files attached to bookings. */
public interface BookingAttachmentDAO
{
  /** Whether the user may add files to the booking. */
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

  /** Records an uploaded file. */
  BookingAttachment create(
      CreateAttachmentRequest request
  ) throws SQLException;

  /** Lists the files of a booking that the user may see. */
  List<BookingAttachment> findByBooking(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId
  ) throws SQLException;

  /** Finds one file of a booking, if the user may see it. */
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