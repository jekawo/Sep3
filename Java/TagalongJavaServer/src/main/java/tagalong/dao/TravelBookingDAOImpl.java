package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.*;

import java.sql.*;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** PostgreSQL implementation of TravelBookingDAO. */
public class TravelBookingDAOImpl implements TravelBookingDAO
{
  private static final DateTimeFormatter TIME_FORMAT = DateTimeFormatter.ofPattern("HH:mm");

  private static final String SELECT_BOOKING =
      "SELECT b.id, b.trip_id, b.kind, b.transport, b.from_place, b.to_place, b.travel_date, "
          + "b.departure_time, b.arrival_time, b.place, b.reference, b.comment, b.created_by, "
          + "COALESCE(u.name, u.username) AS created_by_name, "
          + "(u.deleted_at IS NOT NULL) AS created_by_deleted "
          + "FROM travel_bookings b JOIN users u ON u.id = b.created_by ";

  private static final String SELECT_TRAVELLERS =
      "SELECT t.user_id, COALESCE(u.name, u.username) AS name FROM travel_booking_travellers t JOIN users "
          + "u ON u.id = t.user_id WHERE t.booking_id = ? ORDER BY name";

  private static final String CAN_SEE =
      "(b.created_by = ? OR EXISTS (SELECT 1 FROM travel_booking_travellers a "
          + "WHERE a.booking_id = b.id AND a.user_id = ?)) ";

  // Only the person who added the booking can change or delete it, or anyone once that person
  // has deleted their account (EditRules.canEdit). Needs the user id once.
  private static final String CAN_EDIT =
      "(b.created_by = ? OR EXISTS (SELECT 1 FROM users c "
          + "WHERE c.id = b.created_by AND c.deleted_at IS NOT NULL)) ";

  @Override public TravelBooking create(CreateTravelBookingRequest request)
      throws SQLException
  {
    String bookingSql =
        "INSERT INTO travel_bookings (trip_id, kind, transport, from_place, to_place, travel_date, "
            + "departure_time, arrival_time, place, reference, comment, created_by) "
            + "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?) RETURNING id";

    long bookingId;
    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);
      try
      {
        try (PreparedStatement statement = connection.prepareStatement(bookingSql))
        {
          statement.setLong(1, request.getTripId());
          statement.setString(2, toDbKind(request.getKind()));
          statement.setString(3, toDbTransport(request.getTransport()));
          statement.setString(4, request.getFromPlace().trim());
          statement.setString(5, blankToNull(request.getToPlace()));
          statement.setObject(6, LocalDate.parse(request.getDate()), Types.DATE);
          statement.setObject(7, parseTime(request.getDepartureTime()), Types.TIME);
          statement.setObject(8, parseTime(request.getArrivalTime()), Types.TIME);
          statement.setString(9, blankToNull(request.getPlace()));
          statement.setString(10, blankToNull(request.getReference()));
          statement.setString(11, blankToNull(request.getComment()));
          statement.setLong(12, request.getRequestingUserId());

          try (ResultSet rs = statement.executeQuery())
          {
            rs.next();
            bookingId = rs.getLong("id");
          }
        }

        insertTravellers(connection, bookingId, request.getTravellerIdsList());

        connection.commit();
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }

    // Read it back, so the answer includes the names. The creator can always see it.
    return findById(bookingId, request.getRequestingUserId()).orElseThrow();
  }

  @Override public Optional<TravelBooking> findById(long bookingId, long userId)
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
          TravelBooking.Builder builder = toBuilder(rs);
          builder.addAllTravellers(findTravellers(connection, bookingId));
          return Optional.of(builder.build());
        }
        return Optional.empty();
      }
    }
  }

  @Override public List<TravelBooking> findByTrip(long tripId, long userId)
      throws SQLException
  {
    String sql = SELECT_BOOKING + "WHERE b.trip_id = ? AND " + CAN_SEE
        + "ORDER BY b.travel_date, b.departure_time NULLS FIRST, b.id";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);
      statement.setLong(2, userId);
      statement.setLong(3, userId);

      List<TravelBooking.Builder> builders = new ArrayList<>();
      try (ResultSet rs = statement.executeQuery())
      {
        while (rs.next())
        {
          builders.add(toBuilder(rs));
        }
      }

      Map<Long, List<Traveller>> travellers = findTravellersForTrip(connection, tripId);

      List<TravelBooking> travelBookings = new ArrayList<>();
      for (TravelBooking.Builder builder : builders)
      {
        travelBookings.add(builder
            .addAllTravellers(travellers.getOrDefault(builder.getId(), List.of()))
            .build());
      }
      return travelBookings;
    }
  }

  @Override public Optional<TravelBooking> update(UpdateTravelBookingRequest request, long userId)
      throws SQLException
  {
    String bookingSql =
        "UPDATE travel_bookings b SET kind = ?, transport = ?, from_place = ?, to_place = ?, "
            + "travel_date = ?, departure_time = ?, arrival_time = ?, place = ?, reference = ?, "
            + "comment = ?, updated_at = CURRENT_TIMESTAMP WHERE b.id = ? AND " + CAN_EDIT;

    String deleteTravellersSql = "DELETE FROM travel_booking_travellers WHERE booking_id = ?";

    long bookingId = request.getBookingId();

    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);
      try
      {
        try (PreparedStatement statement = connection.prepareStatement(bookingSql))
        {
          statement.setString(1, toDbKind(request.getKind()));
          statement.setString(2, toDbTransport(request.getTransport()));
          statement.setString(3, request.getFromPlace().trim());
          statement.setString(4, blankToNull(request.getToPlace()));
          statement.setObject(5, LocalDate.parse(request.getDate()), Types.DATE);
          statement.setObject(6, parseTime(request.getDepartureTime()), Types.TIME);
          statement.setObject(7, parseTime(request.getArrivalTime()), Types.TIME);
          statement.setString(8, blankToNull(request.getPlace()));
          statement.setString(9, blankToNull(request.getReference()));
          statement.setString(10, blankToNull(request.getComment()));
          statement.setLong(11, bookingId);
          statement.setLong(12, userId);

          // 0 rows: the booking doesn't exist, or this user didn't create it
          if (statement.executeUpdate() == 0)
          {
            connection.rollback();
            return Optional.empty();
          }
        }

        // Replace the travellers: remove them all, then add the ticked ones
        try (PreparedStatement statement = connection.prepareStatement(deleteTravellersSql))
        {
          statement.setLong(1, bookingId);
          statement.executeUpdate();
        }
        insertTravellers(connection, bookingId, request.getTravellerIdsList());

        connection.commit();
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }

    // Only the creator can save, and the creator can always see it.
    return findById(bookingId, userId);
  }

  @Override public boolean delete(long bookingId, long userId) throws SQLException
  {
    String sql = "DELETE FROM travel_bookings b WHERE b.id = ? AND " + CAN_EDIT;

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, bookingId);
      statement.setLong(2, userId);

      // false: the booking doesn't exist, or this user didn't create it
      return statement.executeUpdate() > 0;
    }
  }

  // One row per ticked person. distinct(), because the same id twice would break the primary key.
  private void insertTravellers(Connection connection, long bookingId, List<Long> travellerIds)
      throws SQLException
  {
    String sql = "INSERT INTO travel_booking_travellers (booking_id, user_id) VALUES (?, ?)";

    try (PreparedStatement statement = connection.prepareStatement(sql))
    {
      for (long userId : travellerIds.stream().distinct().toList())
      {
        statement.setLong(1, bookingId);
        statement.setLong(2, userId);
        statement.addBatch();
      }
      statement.executeBatch();
    }
  }

  /** Builds a booking, without travellers, from the current row. */
  private TravelBooking.Builder toBuilder(ResultSet rs) throws SQLException
  {
    return TravelBooking.newBuilder()
        .setId(rs.getLong("id"))
        .setTripId(rs.getLong("trip_id"))
        .setKind(fromDbKind(rs.getString("kind")))
        .setTransport(fromDbTransport(rs.getString("transport")))
        .setFromPlace(rs.getString("from_place"))
        .setToPlace(nullToEmpty(rs.getString("to_place")))
        .setDate(rs.getObject("travel_date", LocalDate.class).toString())
        .setDepartureTime(formatTime(rs.getObject("departure_time", LocalTime.class)))
        .setArrivalTime(formatTime(rs.getObject("arrival_time", LocalTime.class)))
        .setPlace(nullToEmpty(rs.getString("place")))
        .setReference(nullToEmpty(rs.getString("reference")))
        .setComment(nullToEmpty(rs.getString("comment")))
        .setCreatedBy(rs.getLong("created_by"))
        .setCreatedByName(rs.getString("created_by_name"))
        .setCreatedByDeleted(rs.getBoolean("created_by_deleted"));
  }

  /** Reads the travellers of one booking. */
  private List<Traveller> findTravellers(Connection connection, long bookingId)
      throws SQLException
  {
    try (PreparedStatement statement = connection.prepareStatement(SELECT_TRAVELLERS))
    {
      statement.setLong(1, bookingId);

      try (ResultSet rs = statement.executeQuery())
      {
        List<Traveller> travellers = new ArrayList<>();
        while (rs.next())
        {
          travellers.add(Traveller.newBuilder()
              .setUserId(rs.getLong("user_id"))
              .setName(rs.getString("name"))
              .build());
        }
        return travellers;
      }
    }
  }

  /** Reads the travellers of all a trip's bookings in one query, grouped by booking. */
  private Map<Long, List<Traveller>> findTravellersForTrip(Connection connection, long tripId)
      throws SQLException
  {
    String sql = "SELECT t.booking_id, t.user_id, COALESCE(u.name, u.username) AS name "
        + "FROM travel_booking_travellers t JOIN travel_bookings b ON b.id = t.booking_id "
        + "JOIN users u ON u.id = t.user_id WHERE b.trip_id = ? ORDER BY name";

    try (PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);

      try (ResultSet rs = statement.executeQuery())
      {
        Map<Long, List<Traveller>> travellers = new HashMap<>();
        while (rs.next())
        {
          travellers.computeIfAbsent(rs.getLong("booking_id"), id -> new ArrayList<>())
              .add(Traveller.newBuilder()
                  .setUserId(rs.getLong("user_id"))
                  .setName(rs.getString("name"))
                  .build());
        }
        return travellers;
      }
    }
  }

  /** The booking kind as stored in the database. */
  private String toDbKind(TravelKind travelKind)
  {
    switch (travelKind)
    {
      case TRAVEL_KIND_BOOKING ->
      {
        return "BOOKING";
      }
      case TRAVEL_KIND_AGREEMENT ->
      {
        return "AGREEMENT";
      }
      default ->
      {
        throw new IllegalArgumentException(
            "Unsupported travel booking kind: " + travelKind);
      }
    }
  }

  /** The booking kind read from the database. */
  private TravelKind fromDbKind(String travelKind)
  {
    switch (travelKind)
    {
      case "BOOKING" ->
      {
        return TravelKind.TRAVEL_KIND_BOOKING;
      }
      case "AGREEMENT" ->
      {
        return TravelKind.TRAVEL_KIND_AGREEMENT;
      }
      default ->
      {
        throw new IllegalArgumentException(
            "Unsupported travel booking kind: " + travelKind);
      }
    }
  }

  /** The transport type as stored in the database. */
  private String toDbTransport(TransportType transportType)
  {
    switch (transportType)
    {
      case TRANSPORT_TYPE_TRAIN ->
      {
        return "TRAIN";
      }
      case TRANSPORT_TYPE_FLIGHT ->
      {
        return "FLIGHT";
      }
      case TRANSPORT_TYPE_BUS ->
      {
        return "BUS";
      }
      case TRANSPORT_TYPE_CAR ->
      {
        return "CAR";
      }
      case TRANSPORT_TYPE_FERRY ->
      {
        return "FERRY";
      }
      case TRANSPORT_TYPE_WALK ->
      {
        return "WALK";
      }
      case TRANSPORT_TYPE_OTHER ->
      {
        return "OTHER";
      }
      default ->
      {
        throw new IllegalArgumentException(
            "Unsupported transport type: " + transportType);
      }
    }
  }

  /** The transport type read from the database. */
  private TransportType fromDbTransport(String transportType)
  {
    switch (transportType)
    {
      case "TRAIN" ->
      {
        return TransportType.TRANSPORT_TYPE_TRAIN;
      }
      case "FLIGHT" ->
      {
        return TransportType.TRANSPORT_TYPE_FLIGHT;
      }
      case "BUS" ->
      {
        return TransportType.TRANSPORT_TYPE_BUS;
      }
      case "CAR" ->
      {
        return TransportType.TRANSPORT_TYPE_CAR;
      }
      case "FERRY" ->
      {
        return TransportType.TRANSPORT_TYPE_FERRY;
      }
      case "WALK" ->
      {
        return TransportType.TRANSPORT_TYPE_WALK;
      }
      case "OTHER" ->
      {
        return TransportType.TRANSPORT_TYPE_OTHER;
      }
      default ->
      {
        throw new IllegalArgumentException(
            "Unsupported transport type: " + transportType);
      }
    }
  }

  /** Parses a time, or returns null when none was given. */
  private LocalTime parseTime(String value)
  {
    return value.isBlank() ? null : LocalTime.parse(value);
  }

  // Database to proto: "07:42", or "" when there is no time (proto strings can't be null).
  // Not time.toString(), which can give "07:42:00".
  private static String formatTime(LocalTime time)
  {
    return time == null ? "" : time.format(TIME_FORMAT);
  }

  // Proto to database: "" or only spaces means "not set" and is saved as NULL.
  private static String blankToNull(String text)
  {
    return text == null || text.isBlank() ? null : text.trim();
  }

  // Database to proto: a NULL column becomes "", because the proto setters throw on null.
  private static String nullToEmpty(String text)
  {
    return text == null ? "" : text;
  }
}
