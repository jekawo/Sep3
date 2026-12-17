package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.*;

import java.math.BigDecimal;
import java.sql.*;
import java.time.LocalDate;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** PostgreSQL implementation of StayBookingDAO. */
public class StayBookingDAOImpl implements StayBookingDAO
{
  private static final String SELECT_BOOKING =
      "SELECT b.id, b.trip_id, b.name, b.address, b.check_in, "
          + "b.check_out, b.reference, b.price, b.comment, b.created_by, "
          + "COALESCE(u.name, u.username) AS created_by_name, "
          + "(u.deleted_at IS NOT NULL) AS created_by_deleted "
          + "FROM stay_bookings b JOIN users u ON u.id = b.created_by ";

  private static final String SELECT_GUESTS =
      "SELECT g.user_id, COALESCE(u.name, u.username) AS name "
          + "FROM stay_booking_guests g JOIN users u ON u.id = g.user_id "
          + "WHERE g.booking_id = ? ORDER BY name";

  private static final String CAN_SEE =
      "(b.created_by = ? OR EXISTS (SELECT 1 FROM stay_booking_guests g "
          + "WHERE g.booking_id = b.id AND g.user_id = ?)) ";

  // The same rule as EditRules.canEdit.
  private static final String CAN_EDIT =
      "(b.created_by = ? OR EXISTS (SELECT 1 FROM users c "
          + "WHERE c.id = b.created_by AND c.deleted_at IS NOT NULL)) ";

  @Override public StayBooking create(CreateStayBookingRequest request)
      throws SQLException
  {
    String bookingSql =
        "INSERT INTO stay_bookings (trip_id, name, address, check_in, "
            + "check_out, reference, price, comment, created_by) "
            + "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?) RETURNING id";

    long bookingId;

    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);

      try
      {
        try (PreparedStatement statement = connection.prepareStatement(bookingSql))
        {
          statement.setLong(1, request.getTripId());
          statement.setString(2, request.getName().trim());
          statement.setString(3, blankToNull(request.getAddress()));
          statement.setObject(4, LocalDate.parse(request.getCheckIn()), Types.DATE);
          statement.setObject(5, LocalDate.parse(request.getCheckOut()), Types.DATE);
          statement.setString(6, blankToNull(request.getReference()));
          statement.setBigDecimal(7, request.hasPrice()
              ? BigDecimal.valueOf(request.getPrice()) : null);
          statement.setString(8, blankToNull(request.getComment()));
          statement.setLong(9, request.getRequestingUserId());

          try (ResultSet rs = statement.executeQuery())
          {
            rs.next();
            bookingId = rs.getLong("id");
          }
        }

        insertGuests(connection, bookingId, request.getGuestIdsList());

        connection.commit();
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }

    return findById(bookingId, request.getRequestingUserId()).orElseThrow();
  }

  @Override public Optional<StayBooking> findById(long bookingId, long userId)
      throws SQLException
  {
    String sql = SELECT_BOOKING + "WHERE b.id = ? AND " + CAN_SEE;

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);
      statement.setLong(2, userId);
      statement.setLong(3, userId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (rs.next())
        {
          StayBooking.Builder builder = toBuilder(rs);
          builder.addAllGuests(findGuests(connection, bookingId));

          return Optional.of(builder.build());
        }

        return Optional.empty();
      }
    }
  }

  @Override public List<StayBooking> findByTrip(long tripId, long userId)
      throws SQLException
  {
    String sql = SELECT_BOOKING + "WHERE b.trip_id = ? AND " + CAN_SEE
        + "ORDER BY b.check_in, b.id";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);
      statement.setLong(2, userId);
      statement.setLong(3, userId);

      List<StayBooking.Builder> builders = new ArrayList<>();

      try (ResultSet rs = statement.executeQuery())
      {
        while (rs.next())
        {
          builders.add(toBuilder(rs));
        }
      }

      Map<Long, List<StayGuest>> guests = findGuestsForTrip(connection, tripId);

      List<StayBooking> stayBookings = new ArrayList<>();

      for (StayBooking.Builder builder : builders)
      {
        stayBookings.add(builder
            .addAllGuests(guests.getOrDefault(builder.getId(), List.of()))
            .build());
      }

      return stayBookings;
    }
  }

  @Override public Optional<StayBooking> update(
      UpdateStayBookingRequest request, long userId) throws SQLException
  {
    String bookingSql =
        "UPDATE stay_bookings b SET name = ?, address = ?, check_in = ?, "
            + "check_out = ?, reference = ?, price = ?, comment = ?, "
            + "updated_at = CURRENT_TIMESTAMP WHERE b.id = ? AND " + CAN_EDIT;

    String deleteGuestsSql =
        "DELETE FROM stay_booking_guests WHERE booking_id = ?";

    long bookingId = request.getBookingId();

    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);

      try
      {
        try (PreparedStatement statement = connection.prepareStatement(bookingSql))
        {
          statement.setString(1, request.getName().trim());
          statement.setString(2, blankToNull(request.getAddress()));
          statement.setObject(3, LocalDate.parse(request.getCheckIn()), Types.DATE);
          statement.setObject(4, LocalDate.parse(request.getCheckOut()), Types.DATE);
          statement.setString(5, blankToNull(request.getReference()));
          statement.setBigDecimal(6, request.hasPrice()
              ? BigDecimal.valueOf(request.getPrice()) : null);
          statement.setString(7, blankToNull(request.getComment()));
          statement.setLong(8, bookingId);
          statement.setLong(9, userId);

          if (statement.executeUpdate() == 0)
          {
            connection.rollback();
            return Optional.empty();
          }
        }

        try (PreparedStatement statement = connection.prepareStatement(deleteGuestsSql))
        {
          statement.setLong(1, bookingId);
          statement.executeUpdate();
        }

        insertGuests(connection, bookingId, request.getGuestIdsList());

        connection.commit();
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }

    return findById(bookingId, userId);
  }

  @Override public boolean delete(long bookingId, long userId)
      throws SQLException
  {
    String sql = "DELETE FROM stay_bookings b WHERE b.id = ? AND " + CAN_EDIT;

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);
      statement.setLong(2, userId);

      return statement.executeUpdate() > 0;
    }
  }

  /** Links the guests to a booking. */
  private void insertGuests(Connection connection, long bookingId,
      List<Long> guestIds) throws SQLException
  {
    String sql =
        "INSERT INTO stay_booking_guests (booking_id, user_id) VALUES (?, ?)";

    try (PreparedStatement statement = connection.prepareStatement(sql))
    {
      for (long userId : guestIds.stream().distinct().toList())
      {
        statement.setLong(1, bookingId);
        statement.setLong(2, userId);
        statement.addBatch();
      }

      statement.executeBatch();
    }
  }

  /** Builds a stay, without guests, from the current row. */
  private StayBooking.Builder toBuilder(ResultSet rs) throws SQLException
  {
    StayBooking.Builder builder = StayBooking.newBuilder()
        .setId(rs.getLong("id"))
        .setTripId(rs.getLong("trip_id"))
        .setName(rs.getString("name"))
        .setAddress(nullToEmpty(rs.getString("address")))
        .setCheckIn(rs.getObject("check_in", LocalDate.class).toString())
        .setCheckOut(rs.getObject("check_out", LocalDate.class).toString())
        .setReference(nullToEmpty(rs.getString("reference")))
        .setComment(nullToEmpty(rs.getString("comment")))
        .setCreatedBy(rs.getLong("created_by"))
        .setCreatedByName(rs.getString("created_by_name"))
        .setCreatedByDeleted(rs.getBoolean("created_by_deleted"));

    BigDecimal price = rs.getBigDecimal("price");

    if (price != null)
    {
      builder.setPrice(price.doubleValue());
    }

    return builder;
  }

  /** Reads the guests of one stay. */
  private List<StayGuest> findGuests(Connection connection, long bookingId)
      throws SQLException
  {
    try (PreparedStatement statement = connection.prepareStatement(SELECT_GUESTS))
    {
      statement.setLong(1, bookingId);

      try (ResultSet rs = statement.executeQuery())
      {
        List<StayGuest> guests = new ArrayList<>();

        while (rs.next())
        {
          guests.add(StayGuest.newBuilder()
              .setUserId(rs.getLong("user_id"))
              .setName(rs.getString("name"))
              .build());
        }

        return guests;
      }
    }
  }

  /** Reads the guests of all a trip's stays in one query, grouped by stay. */
  private Map<Long, List<StayGuest>> findGuestsForTrip(
      Connection connection, long tripId) throws SQLException
  {
    String sql =
        "SELECT g.booking_id, g.user_id, COALESCE(u.name, u.username) AS name "
            + "FROM stay_booking_guests g "
            + "JOIN stay_bookings b ON b.id = g.booking_id "
            + "JOIN users u ON u.id = g.user_id "
            + "WHERE b.trip_id = ? ORDER BY name";

    try (PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);

      try (ResultSet rs = statement.executeQuery())
      {
        Map<Long, List<StayGuest>> guests = new HashMap<>();

        while (rs.next())
        {
          guests.computeIfAbsent(rs.getLong("booking_id"), id -> new ArrayList<>())
              .add(StayGuest.newBuilder()
                  .setUserId(rs.getLong("user_id"))
                  .setName(rs.getString("name"))
                  .build());
        }

        return guests;
      }
    }
  }

  /** Stores blank text as NULL. */
  private static String blankToNull(String text)
  {
    return text == null || text.isBlank() ? null : text.trim();
  }

  /** Protobuf strings cannot be null, so missing values become empty strings. */
  private static String nullToEmpty(String text)
  {
    return text == null ? "" : text;
  }
}