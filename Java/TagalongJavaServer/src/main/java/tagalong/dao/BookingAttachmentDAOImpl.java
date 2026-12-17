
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

/** PostgreSQL implementation of BookingAttachmentDAO. Stay and travel bookings share the queries. */
public class BookingAttachmentDAOImpl implements BookingAttachmentDAO
{
  private static final int MAX_FILES = 10;

  private static final String SELECT_ATTACHMENT = """
      SELECT a.*, COALESCE(u.name, u.username) AS uploader_name,
          COALESCE(
              (SELECT s.trip_id FROM stay_bookings s WHERE s.id = a.stay_booking_id),
              (SELECT t.trip_id FROM travel_bookings t WHERE t.id = a.travel_booking_id)
          ) AS trip_id
      FROM booking_attachments a
      JOIN users u ON u.id = a.uploaded_by
      """;

  /** The table and column names of one kind of booking. */
  private record BookingTables(
      String bookingTable,
      String participantTable,
      String foreignKey)
  {
  }

  /** The tables of a booking type. */
  private static BookingTables getTables(
      AttachmentBookingType bookingType)
  {
    return switch (bookingType)
    {
      case ATTACHMENT_BOOKING_TYPE_STAY ->
          new BookingTables(
              "stay_bookings",
              "stay_booking_guests",
              "stay_booking_id");

      case ATTACHMENT_BOOKING_TYPE_TRAVEL ->
          new BookingTables(
              "travel_bookings",
              "travel_booking_travellers",
              "travel_booking_id");

      default -> throw new IllegalArgumentException(
          "Invalid booking type.");
    };
  }

  /** The SQL condition for seeing a booking: its creator or one of the people on it. */
  private String canSee(BookingTables tables)
  {
    return """
        EXISTS (
            SELECT 1
            FROM %s b
            JOIN trip_members m ON m.trip_id = b.trip_id
            WHERE b.id = a.%s
            AND m.user_id = ?
            AND (
                b.created_by = ?
                OR EXISTS (
                    SELECT 1
                    FROM %s p
                    WHERE p.booking_id = b.id
                    AND p.user_id = ?
                )
            )
        )
        """.formatted(
        tables.bookingTable(),
        tables.foreignKey(),
        tables.participantTable());
  }

  @Override
  public boolean canUpload(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    BookingTables tables = getTables(bookingType);

    try (Connection connection =
        DatabaseConnection.getConnection())
    {
      return canUpload(
          connection, tables, bookingId, userId);
    }
  }

  /** Whether the user created the booking and is still a member of the trip. */
  private boolean canUpload(
      Connection connection,
      BookingTables tables,
      long bookingId,
      long userId) throws SQLException
  {
    String sql = """
        SELECT 1
        FROM %s b
        JOIN trip_members m ON m.trip_id = b.trip_id
        WHERE b.id = ?
        AND b.created_by = ?
        AND m.user_id = ?
        """.formatted(tables.bookingTable());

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
  public long findTripId(
      long bookingId,
      AttachmentBookingType bookingType) throws SQLException
  {
    String sql = "SELECT trip_id FROM " + getTables(bookingType).bookingTable()
        + " WHERE id = ?";

    try (Connection connection = DatabaseConnection.getConnection();
         PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (!rs.next())
        {
          throw new SQLException("The booking does not exist.");
        }
        return rs.getLong("trip_id");
      }
    }
  }

  @Override
  public BookingAttachment create(
      CreateAttachmentRequest request) throws SQLException
  {
    AttachmentBookingType bookingType =
        request.getBookingType();

    BookingTables tables = getTables(bookingType);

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
        lockBooking(connection, tables, bookingId);

        if (!canUpload(
            connection, tables, bookingId, userId))
        {
          throw new SecurityException(
              "No permission to upload attachments.");
        }

        if (countAttachments(
            connection, tables, bookingId) >= MAX_FILES)
        {
          throw new IllegalStateException(
              "A booking can have a maximum of 10 files.");
        }

        long attachmentId =
            insertAttachment(connection, tables, request);

        BookingAttachment attachment =
            findAttachment(
                connection,
                tables,
                attachmentId,
                bookingId,
                bookingType,
                userId
            ).orElseThrow(() -> new SecurityException(
                "Attachment is inaccessible."));

        connection.commit();

        return attachment;
      }
      catch (SQLException | RuntimeException e)
      {
        try
        {
          connection.rollback();
        }
        catch (SQLException rollbackException)
        {
          e.addSuppressed(rollbackException);
        }

        throw e;
      }
    }
  }

  /** Locks the booking row so two uploads cannot both pass the file limit. */
  private void lockBooking(
      Connection connection,
      BookingTables tables,
      long bookingId) throws SQLException
  {
    String sql = """
        SELECT id
        FROM %s
        WHERE id = ?
        FOR UPDATE
        """.formatted(tables.bookingTable());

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

  /** Counts the files already on a booking. */
  private int countAttachments(
      Connection connection,
      BookingTables tables,
      long bookingId) throws SQLException
  {
    String sql = """
        SELECT COUNT(*)
        FROM booking_attachments
        WHERE %s = ?
        """.formatted(tables.foreignKey());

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

  /** Inserts the metadata row and returns its id. */
  private long insertAttachment(
      Connection connection,
      BookingTables tables,
      CreateAttachmentRequest request) throws SQLException
  {
    String sql = """
        INSERT INTO booking_attachments (
            %s,
            file_name,
            stored_file_name,
            content_type,
            size_bytes,
            uploaded_by,
            wrapped_file_key
        )
        VALUES (?, ?, ?, ?, ?, ?, ?)
        RETURNING id
        """.formatted(tables.foreignKey());

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, request.getBookingId());
      statement.setString(2, request.getFileName());
      statement.setString(3, request.getStoredFileName());
      statement.setString(4, request.getContentType());
      statement.setLong(5, request.getSizeBytes());
      statement.setLong(6, request.getRequestingUserId());
      statement.setString(7, request.getWrappedFileKey());

      try (ResultSet rs = statement.executeQuery())
      {
        rs.next();
        return rs.getLong("id");
      }
    }
  }

  /** Whether the user may see the booking. */
  private boolean canReadBooking(
      Connection connection,
      BookingTables tables,
      long bookingId,
      long userId) throws SQLException
  {
    String sql = """
        SELECT 1
        FROM %s b
        JOIN trip_members m ON m.trip_id = b.trip_id
        WHERE b.id = ?
        AND m.user_id = ?
        AND (
            b.created_by = ?
            OR EXISTS (
                SELECT 1
                FROM %s p
                WHERE p.booking_id = b.id
                AND p.user_id = ?
            )
        )
        """.formatted(
        tables.bookingTable(),
        tables.participantTable());

    try (PreparedStatement statement =
        connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);
      statement.setLong(2, userId);
      statement.setLong(3, userId);
      statement.setLong(4, userId);

      try (ResultSet rs = statement.executeQuery())
      {
        return rs.next();
      }
    }
  }

  @Override
  public List<BookingAttachment> findByBooking(
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    BookingTables tables = getTables(bookingType);

    String sql = SELECT_ATTACHMENT
        + " WHERE a." + tables.foreignKey() + " = ? AND "
        + canSee(tables)
        + " ORDER BY a.uploaded_at, a.id";

    List<BookingAttachment> attachments =
        new ArrayList<>();

    try (Connection connection =
        DatabaseConnection.getConnection())
    {
      if (!canReadBooking(
          connection, tables, bookingId, userId))
      {
        throw new SecurityException(
            "Booking does not exist or is inaccessible.");
      }

      try (PreparedStatement statement =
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
            attachments.add(
                toAttachment(rs, tables, bookingType));
          }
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
    BookingTables tables = getTables(bookingType);

    try (Connection connection =
        DatabaseConnection.getConnection())
    {
      return findAttachment(
          connection,
          tables,
          attachmentId,
          bookingId,
          bookingType,
          userId
      );
    }
  }

  /** Reads one attachment row of a booking. */
  private Optional<BookingAttachment> findAttachment(
      Connection connection,
      BookingTables tables,
      long attachmentId,
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    String sql = SELECT_ATTACHMENT
        + " WHERE a.id = ?"
        + " AND a." + tables.foreignKey() + " = ? AND "
        + canSee(tables);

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
          return Optional.of(
              toAttachment(rs, tables, bookingType));
        }

        return Optional.empty();
      }
    }
  }

  /** Builds a BookingAttachment from the current row. */
  private BookingAttachment toAttachment(
      ResultSet rs,
      BookingTables tables,
      AttachmentBookingType bookingType) throws SQLException
  {
    return BookingAttachment.newBuilder()
        .setId(rs.getLong("id"))
        .setBookingId(rs.getLong(tables.foreignKey()))
        .setBookingType(bookingType)
        .setFileName(rs.getString("file_name"))
        .setStoredFileName(rs.getString("stored_file_name"))
        .setContentType(rs.getString("content_type"))
        .setSizeBytes(rs.getLong("size_bytes"))
        .setUploadedBy(rs.getLong("uploaded_by"))
        .setUploaderName(rs.getString("uploader_name"))
        .setTripId(rs.getLong("trip_id"))
        .setWrappedFileKey(rs.getString("wrapped_file_key"))
        .setUploadedAt(
            Timestamps.toProto(
                rs.getTimestamp("uploaded_at").toInstant()))
        .build();
  }

  @Override
  public Optional<String> delete(
      long attachmentId,
      long bookingId,
      AttachmentBookingType bookingType,
      long userId) throws SQLException
  {
    BookingTables tables = getTables(bookingType);

    String sql = """
      DELETE FROM booking_attachments a
      WHERE a.id = ?
      AND a.%s = ?
      AND EXISTS (
          SELECT 1
          FROM %s b
          JOIN trip_members m ON m.trip_id = b.trip_id
          WHERE b.id = a.%s
          AND b.created_by = ?
          AND m.user_id = ?
      )
      RETURNING stored_file_name
      """.formatted(
        tables.foreignKey(),
        tables.bookingTable(),
        tables.foreignKey());

    try (Connection connection =
        DatabaseConnection.getConnection();
        PreparedStatement statement =
            connection.prepareStatement(sql))
    {
      statement.setLong(1, attachmentId);
      statement.setLong(2, bookingId);
      statement.setLong(3, userId);
      statement.setLong(4, userId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (rs.next())
        {
          return Optional.of(
              rs.getString("stored_file_name"));
        }

        return Optional.empty();
      }
    }
  }
}
