package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.database.Timestamps;
import tagalong.grpc.AttachmentBookingType;
import tagalong.grpc.BookingAttachment;
import tagalong.grpc.CreateAttachmentRequest;

import java.sql.*;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

public class BookingAttachmentDAOImpl implements BookingAttachmentDAO
{
  private static final int MAX_FILES = 10;

  private static final String SELECT_ATTACHMENT = """
        SELECT a.*, COALESCE(u.name, u.username) AS uploader_name
        FROM booking_attachments a
        JOIN users u ON u.id = a.uploaded_by
        """;

  private static final String CAN_SEE_TRAVEL = """
        EXISTS (
            SELECT 1
            FROM travel_bookings b
            JOIN trip_members m ON m.trip_id = b.trip_id
            WHERE b.id = a.travel_booking_id
            AND m.user_id = ?
            AND (
                b.created_by = ?
                OR EXISTS (
                    SELECT 1
                    FROM travel_booking_travellers t
                    WHERE t.booking_id = b.id
                    AND t.user_id = ?
                )
            )
        )
        """;

  private static void requireTravel(
      AttachmentBookingType bookingType)
  {
    if (bookingType ==
        AttachmentBookingType.ATTACHMENT_BOOKING_TYPE_STAY)
    {
      throw new UnsupportedOperationException(
          "Stay attachments are not implemented yet.");
    }

    if (bookingType !=
        AttachmentBookingType.ATTACHMENT_BOOKING_TYPE_TRAVEL)
    {
      throw new IllegalArgumentException(
          "Invalid booking type.");
    }
  }

  @Override
  public boolean canUpload(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    requireTravel(bookingType);

    try (Connection connection =
        DatabaseConnection.getConnection())
    {
      return canUploadTravel(
          connection, bookingId, userId);
    }
  }

  private boolean canUploadTravel(
      Connection connection,
      long bookingId,
      long userId) throws SQLException
  {
    String sql = """
            SELECT 1
            FROM travel_bookings b
            JOIN trip_members m ON m.trip_id = b.trip_id
            WHERE b.id = ?
            AND b.created_by = ?
            AND m.user_id = ?
            """;

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);
      statement.setLong(2, userId);
      statement.setLong(3, userId);

      try (ResultSet rs = statement.executeQuery())
      {
        return rs.next();
      }
    }
  }

  @Override
  public BookingAttachment create(
      CreateAttachmentRequest request) throws SQLException
  {
    requireTravel(request.getBookingType());

    long bookingId = request.getBookingId();
    long userId = request.getRequestingUserId();

    try (Connection connection =
        DatabaseConnection.getConnection())
    {
      connection.setTransactionIsolation(
          Connection.TRANSACTION_READ_COMMITTED);

      connection.setAutoCommit(false);

      try
      {
        lockTravelBooking(connection, bookingId);

        if (!canUploadTravel(
            connection, bookingId, userId))
        {
          throw new SecurityException(
              "No permission to upload attachments.");
        }

        if (countTravelAttachments(
            connection, bookingId) >= MAX_FILES)
        {
          throw new IllegalStateException(
              "A booking can have a maximum of 10 files.");
        }

        long attachmentId =
            insertTravelAttachment(connection, request);

        BookingAttachment attachment =
            findTravelAttachment(
                connection,
                attachmentId,
                bookingId,
                userId
            ).orElseThrow();

        connection.commit();

        return attachment;
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }
  }

  private void lockTravelBooking(
      Connection connection,
      long bookingId) throws SQLException
  {
    String sql = """
            SELECT id
            FROM travel_bookings
            WHERE id = ?
            FOR UPDATE
            """;

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (!rs.next())
        {
          throw new SecurityException(
              "Booking does not exist or is inaccessible.");
        }
      }
    }
  }

  private int countTravelAttachments(
      Connection connection,
      long bookingId) throws SQLException
  {
    String sql = """
            SELECT COUNT(*)
            FROM booking_attachments
            WHERE travel_booking_id = ?
            """;

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);

      try (ResultSet rs = statement.executeQuery())
      {
        rs.next();
        return rs.getInt(1);
      }
    }
  }

  private long insertTravelAttachment(
      Connection connection,
      CreateAttachmentRequest request) throws SQLException
  {
    String sql = """
            INSERT INTO booking_attachments (
                travel_booking_id,
                file_name,
                stored_file_name,
                content_type,
                size_bytes,
                uploaded_by
            )
            VALUES (?, ?, ?, ?, ?, ?)
            RETURNING id
            """;

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, request.getBookingId());
      statement.setString(2, request.getFileName());
      statement.setString(3, request.getStoredFileName());
      statement.setString(4, request.getContentType());
      statement.setLong(5, request.getSizeBytes());
      statement.setLong(6, request.getRequestingUserId());

      try (ResultSet rs = statement.executeQuery())
      {
        rs.next();
        return rs.getLong("id");
      }
    }
  }

  @Override
  public List<BookingAttachment> findByBooking(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    requireTravel(bookingType);

    String sql = SELECT_ATTACHMENT
        + " WHERE a.travel_booking_id = ? AND "
        + CAN_SEE_TRAVEL
        + " ORDER BY a.uploaded_at, a.id";

    List<BookingAttachment> attachments =
        new ArrayList<>();

    try (Connection connection =
        DatabaseConnection.getConnection();
        PreparedStatement statement =
            connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);
      statement.setLong(2, userId);
      statement.setLong(3, userId);
      statement.setLong(4, userId);

      try (ResultSet rs = statement.executeQuery())
      {
        while (rs.next())
        {
          attachments.add(toAttachment(rs));
        }
      }
    }

    return attachments;
  }

  @Override
  public Optional<BookingAttachment> findById(
      long attachmentId,
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    requireTravel(bookingType);

    try (Connection connection =
        DatabaseConnection.getConnection())
    {
      return findTravelAttachment(
          connection,
          attachmentId,
          bookingId,
          userId
      );
    }
  }

  private Optional<BookingAttachment> findTravelAttachment(
      Connection connection,
      long attachmentId,
      long bookingId,
      long userId) throws SQLException
  {
    String sql = SELECT_ATTACHMENT
        + " WHERE a.id = ?"
        + " AND a.travel_booking_id = ? AND "
        + CAN_SEE_TRAVEL;

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, attachmentId);
      statement.setLong(2, bookingId);
      statement.setLong(3, userId);
      statement.setLong(4, userId);
      statement.setLong(5, userId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (rs.next())
        {
          return Optional.of(toAttachment(rs));
        }

        return Optional.empty();
      }
    }
  }

  private BookingAttachment toAttachment(
      ResultSet rs) throws SQLException
  {
    return BookingAttachment.newBuilder()
        .setId(rs.getLong("id"))
        .setBookingId(rs.getLong("travel_booking_id"))
        .setBookingType(
            AttachmentBookingType
                .ATTACHMENT_BOOKING_TYPE_TRAVEL)
        .setFileName(rs.getString("file_name"))
        .setStoredFileName(rs.getString("stored_file_name"))
        .setContentType(rs.getString("content_type"))
        .setSizeBytes(rs.getLong("size_bytes"))
        .setUploadedBy(rs.getLong("uploaded_by"))
        .setUploaderName(rs.getString("uploader_name"))
        .setUploadedAt(
            Timestamps.toProto(
                rs.getTimestamp("uploaded_at").toInstant()))
        .build();
  }
}