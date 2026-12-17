package tagalong.dao;

import com.google.protobuf.Timestamp;
import tagalong.database.DatabaseConnection;
import tagalong.grpc.Activity;
import tagalong.grpc.CreateActivityRequest;

import java.math.BigDecimal;
import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Types;
import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalTime;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/** PostgreSQL implementation of ActivityDAO. */
public class ActivityDAOImpl implements ActivityDAO
{
  private static final String SELECT =
      "SELECT a.id, a.trip_id, a.title, a.description, a.price_per_person, a.location, "
          + "a.link, a.category, a.activity_date, a.start_time, a.end_time, "
          + "a.created_by, a.created_at, " + UserNames.shownUsername("u") + " AS created_by_username, "
          + "(u.deleted_at IS NOT NULL) AS created_by_deleted "
          + "FROM activities a JOIN users u ON u.id = a.created_by ";

  @Override public Activity create(CreateActivityRequest request)
      throws SQLException
  {
    String sql =
        "INSERT INTO activities (trip_id, title, description, price_per_person, "
            + "location, link, category, activity_date, start_time, end_time, created_by) "
            + "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?) RETURNING id";

    long activityId;
    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, request.getTripId());
      statement.setString(2, request.getTitle().trim());
      statement.setString(3, request.getDescription());
      if (request.hasPricePerPerson())
      {
        statement.setBigDecimal(4,
            BigDecimal.valueOf(request.getPricePerPerson()));
      }
      else
      {
        statement.setNull(4, Types.NUMERIC);
      }
      statement.setString(5, request.getLocation());
      statement.setString(6, request.getLink());
      statement.setString(7, request.getCategory());
      // An empty string means "not set", which is stored as NULL.
      statement.setObject(8, request.getDate().isBlank() ?
          null :
          LocalDate.parse(request.getDate()), Types.DATE);
      statement.setObject(9, parseTime(request.getStartTime()), Types.TIME);
      statement.setObject(10, parseTime(request.getEndTime()), Types.TIME);
      statement.setLong(11, request.getRequestingUserId());

      try (ResultSet rs = statement.executeQuery())
      {
        rs.next();
        activityId = rs.getLong("id");
      }
    }

    return findById(activityId).orElseThrow();
  }

  @Override public Optional<Activity> findById(long activityId)
      throws SQLException
  {
    String sql = SELECT + "WHERE a.id = ?";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, activityId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (rs.next())
        {
          return Optional.of(toActivity(rs));
        }
        return Optional.empty();
      }
    }
  }

  @Override public List<Activity> findByTrip(long tripId) throws SQLException
  {
    String sql = SELECT + "WHERE a.trip_id = ? ORDER BY a.created_at, a.id";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);

      try (ResultSet rs = statement.executeQuery())
      {
        List<Activity> activities = new ArrayList<>();
        while (rs.next())
        {
          activities.add(toActivity(rs));
        }
        return activities;
      }
    }
  }

  /** Builds an Activity from the current row. */
  private Activity toActivity(ResultSet rs) throws SQLException
  {
    Instant createdAt = rs.getTimestamp("created_at").toInstant();
    LocalDate date = rs.getObject("activity_date", LocalDate.class);
    LocalTime startTime = rs.getObject("start_time", LocalTime.class);
    LocalTime endTime = rs.getObject("end_time", LocalTime.class);

    Activity.Builder builder = Activity.newBuilder().setId(rs.getLong("id"))
        .setTripId(rs.getLong("trip_id")).setTitle(rs.getString("title"))
        .setDescription(nullToEmpty(rs.getString("description")))
        .setLocation(nullToEmpty(rs.getString("location")))
        .setLink(nullToEmpty(rs.getString("link")))
        .setCategory(nullToEmpty(rs.getString("category")))
        .setDate(date == null ? "" : date.toString())
        .setStartTime(startTime == null ? "" : startTime.toString())
        .setEndTime(endTime == null ? "" : endTime.toString())
        .setCreatedBy(rs.getLong("created_by"))
        .setCreatedByUsername(rs.getString("created_by_username"))
        .setCreatedByDeleted(rs.getBoolean("created_by_deleted")).setCreatedAt(
            Timestamp.newBuilder().setSeconds(createdAt.getEpochSecond())
                .setNanos(createdAt.getNano()).build());

    BigDecimal price = rs.getBigDecimal("price_per_person");
    if (price != null)
    {
      builder.setPricePerPerson(price.doubleValue());
    }
    return builder.build();
  }

  /** Parses a time, or returns null when none was given. */
  private LocalTime parseTime(String value)
  {
    return value.isBlank() ? null : LocalTime.parse(value);
  }

  /** Protobuf strings cannot be null, so missing values become empty strings. */
  private String nullToEmpty(String value)
  {
    return value == null ? "" : value;
  }

  @Override public Activity update(Activity activity) throws SQLException
  {
    String sql = "UPDATE activities SET title = ?, description = ?, "
        + "location = ?, link = ?, category = ?, "
        + "activity_date = ?, start_time = ?, end_time = ?, "
        + "price_per_person = ? WHERE id = ?";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))

    {
      statement.setString(1, activity.getTitle().trim());
      statement.setString(2, activity.getDescription());
      statement.setString(3, activity.getLocation());
      statement.setString(4, activity.getLink());
      statement.setString(5, activity.getCategory());
      statement.setObject(6, activity.getDate().isBlank() ?
          null :
          LocalDate.parse(activity.getDate()), Types.DATE);
      statement.setObject(7, parseTime(activity.getStartTime()), Types.TIME);
      statement.setObject(8, parseTime(activity.getEndTime()), Types.TIME);
      if (activity.hasPricePerPerson())
      {
        statement.setBigDecimal(9,
            BigDecimal.valueOf(activity.getPricePerPerson()));
      }
      else
      {
        statement.setNull(9, Types.NUMERIC);
      }

      statement.setLong(10, activity.getId());

      statement.executeUpdate();
    }

    return findById(activity.getId()).orElseThrow();
  }

  @Override public boolean delete(long activityId) throws SQLException
  {
    String sql = "DELETE FROM activities WHERE id = ?";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, activityId);

      return statement.executeUpdate() > 0;
    }
  }
}

