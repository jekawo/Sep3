
package tagalong.server;

import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import tagalong.dao.BookingAttachmentDAO;
import tagalong.grpc.*;

import java.sql.SQLException;
import java.util.Locale;
import java.util.logging.Level;
import java.util.logging.Logger;
import java.util.regex.Pattern;

/** gRPC service for the metadata of booking files. */
public class BookingAttachmentServiceImpl
    extends BookingAttachmentServiceGrpc.BookingAttachmentServiceImplBase
{
  private static final long MAX_FILE_SIZE = 5 * 1024 * 1024;

  private static final Logger LOGGER =
      Logger.getLogger(BookingAttachmentServiceImpl.class.getName());

  private final BookingAttachmentDAO attachmentDAO;

  public BookingAttachmentServiceImpl(
      BookingAttachmentDAO attachmentDAO)
  {
    this.attachmentDAO = attachmentDAO;
  }

  @Override
  public void checkUploadAccess(
      CheckUploadAccessRequest request,
      StreamObserver<CheckUploadAccessResponse> responseObserver)
  {
    try
    {
      validateRequest(
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      if (!attachmentDAO.canUpload(
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId()))
      {
        responseObserver.onError(
            Status.PERMISSION_DENIED
                .withDescription("No permission to upload attachments.")
                .asRuntimeException());

        return;
      }

      responseObserver.onNext(CheckUploadAccessResponse.newBuilder()
          .setTripId(attachmentDAO.findTripId(
              request.getBookingId(), request.getBookingType()))
          .build());
      responseObserver.onCompleted();
    }
    catch (IllegalArgumentException e)
    {
      responseObserver.onError(
          Status.INVALID_ARGUMENT
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
  }

  @Override
  public void createAttachment(
      CreateAttachmentRequest request,
      StreamObserver<BookingAttachment> responseObserver)
  {
    try
    {
      validateRequest(
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      validateMetadata(request);

      BookingAttachment attachment =
          attachmentDAO.create(request);

      responseObserver.onNext(attachment);
      responseObserver.onCompleted();
    }
    catch (IllegalArgumentException e)
    {
      responseObserver.onError(
          Status.INVALID_ARGUMENT
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SecurityException e)
    {
      responseObserver.onError(
          Status.PERMISSION_DENIED
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (IllegalStateException e)
    {
      responseObserver.onError(
          Status.RESOURCE_EXHAUSTED
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
  }

  @Override
  public void listAttachments(
      ListAttachmentsRequest request,
      StreamObserver<ListAttachmentsResponse> responseObserver)
  {
    try
    {
      validateRequest(
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      ListAttachmentsResponse response =
          ListAttachmentsResponse.newBuilder()
              .addAllAttachments(
                  attachmentDAO.findByBooking(
                      request.getBookingId(),
                      request.getBookingType(),
                      request.getRequestingUserId()))
              .build();

      responseObserver.onNext(response);
      responseObserver.onCompleted();
    }
    catch (IllegalArgumentException e)
    {
      responseObserver.onError(
          Status.INVALID_ARGUMENT
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SecurityException e)
    {
      responseObserver.onError(
          Status.PERMISSION_DENIED
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
  }

  @Override
  public void getAttachment(
      GetAttachmentRequest request,
      StreamObserver<BookingAttachment> responseObserver)
  {
    try
    {
      validateRequest(
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      if (request.getAttachmentId() <= 0)
      {
        throw new IllegalArgumentException(
            "Invalid attachment ID.");
      }

      var attachment = attachmentDAO.findById(
          request.getAttachmentId(),
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      if (attachment.isEmpty())
      {
        responseObserver.onError(
            Status.NOT_FOUND
                .withDescription("Attachment not found.")
                .asRuntimeException());

        return;
      }

      responseObserver.onNext(attachment.get());
      responseObserver.onCompleted();
    }
    catch (IllegalArgumentException e)
    {
      responseObserver.onError(
          Status.INVALID_ARGUMENT
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
  }

  @Override
  public void deleteAttachment(
      DeleteAttachmentRequest request,
      StreamObserver<DeleteAttachmentResponse> responseObserver)
  {
    try
    {
      validateRequest(
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      if (request.getAttachmentId() <= 0)
      {
        throw new IllegalArgumentException(
            "Invalid attachment ID.");
      }

      var storedFileName = attachmentDAO.delete(
          request.getAttachmentId(),
          request.getBookingId(),
          request.getBookingType(),
          request.getRequestingUserId());

      if (storedFileName.isEmpty())
      {
        responseObserver.onError(
            Status.NOT_FOUND
                .withDescription(
                    "Attachment not found or inaccessible.")
                .asRuntimeException());

        return;
      }

      responseObserver.onNext(
          DeleteAttachmentResponse.newBuilder()
              .setStoredFileName(storedFileName.get())
              .build());

      responseObserver.onCompleted();
    }
    catch (IllegalArgumentException e)
    {
      responseObserver.onError(
          Status.INVALID_ARGUMENT
              .withDescription(e.getMessage())
              .asRuntimeException());
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
  }

  /** Checks the ids and booking type of a request. */
  private void validateRequest(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId)
  {
    if (bookingId <= 0 || userId <= 0)
    {
      throw new IllegalArgumentException(
          "Invalid booking or user ID.");
    }

    if (bookingType !=
        AttachmentBookingType.ATTACHMENT_BOOKING_TYPE_STAY
        && bookingType !=
        AttachmentBookingType.ATTACHMENT_BOOKING_TYPE_TRAVEL)
    {
      throw new IllegalArgumentException(
          "Invalid booking type.");
    }
  }

  /** Checks the name, type and size of a new file. */
  private void validateMetadata(
      CreateAttachmentRequest request)
  {
    if (request.getFileName().isBlank()
        || request.getStoredFileName().isBlank())
    {
      throw new IllegalArgumentException(
          "File name is required.");
    }

    if (request.getSizeBytes() <= 0
        || request.getSizeBytes() > MAX_FILE_SIZE)
    {
      throw new IllegalArgumentException(
          "Invalid file size.");
    }

    String fileName = request.getFileName()
        .toLowerCase(Locale.ROOT);

    // Validate that the file extension matches its declared MIME type.
    String extension = switch (request.getContentType())
    {
      case "application/pdf" -> ".pdf";
      case "image/png" -> ".png";
      case "image/jpeg" ->
          fileName.endsWith(".jpeg") ? ".jpeg" : ".jpg";

      default -> throw new IllegalArgumentException(
          "Only PDF, PNG and JPEG files are allowed.");
    };

    if (!fileName.endsWith(extension))
    {
      throw new IllegalArgumentException(
          "Invalid file extension.");
    }

    String storedFileName = request.getStoredFileName();

    if (!storedFileName.matches(
        "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-"
            + "[0-9a-f]{4}-[0-9a-f]{12}"
            + Pattern.quote(extension)))
    {
      throw new IllegalArgumentException(
          "Invalid stored file name.");
    }
  }

  /** An INTERNAL error for a database failure. */
  private Throwable internalError(SQLException e)
  {
    LOGGER.log(Level.SEVERE,
        "Booking attachment database operation failed.", e);

    return Status.INTERNAL
        .withDescription("Database operation failed.")
        .asRuntimeException();
  }
}
