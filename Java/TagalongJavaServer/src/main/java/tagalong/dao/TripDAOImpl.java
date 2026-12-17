package tagalong.dao;

import com.google.protobuf.Timestamp;
import tagalong.grpc.Member;
import tagalong.grpc.Trip;
import tagalong.database.DatabaseConnection;

import java.math.BigDecimal;
import java.sql.Connection;
import java.sql.Date;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Types;
import java.time.Instant;
import java.time.LocalDate;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** PostgreSQL implementation of TripDAO. */
public class TripDAOImpl implements TripDAO
{
    @Override
    public Trip create(long userId, String title, String destination,
                       String startDate, String endDate, String description,
                       Double budget) throws SQLException
    {
        String tripSql = "INSERT INTO trips (title, destination, start_date, end_date, "
                + "description, created_by, budget) VALUES (?, ?, ?, ?, ?, ?, ?) RETURNING id";
        String memberSql = "INSERT INTO trip_members (trip_id, user_id) VALUES (?, ?)";

        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);
            try
            {
                long tripId;
                try (PreparedStatement statement = connection.prepareStatement(tripSql))
                {
                    statement.setString(1, title);
                    statement.setString(2, destination.isBlank() ? null : destination);
                    statement.setDate(3, toDate(startDate));
                    statement.setDate(4, toDate(endDate));
                    statement.setString(5, description);
                    statement.setLong(6, userId);
                    if (budget == null)
                    {
                        statement.setNull(7, Types.NUMERIC);
                    }
                    else
                    {
                        statement.setBigDecimal(7, BigDecimal.valueOf(budget));
                    }

                    try (ResultSet rs = statement.executeQuery())
                    {
                        rs.next();
                        tripId = rs.getLong("id");
                    }
                }

                try (PreparedStatement statement = connection.prepareStatement(memberSql))
                {
                    statement.setLong(1, tripId);
                    statement.setLong(2, userId);
                    statement.executeUpdate();
                }

                connection.commit();

                // Read it back, so the answer includes the member list.
                return findById(tripId).orElseThrow();
            }
            catch (SQLException e)
            {
                connection.rollback();
                throw e;
            }
        }
    }

    private static final String SELECT_TRIP = "SELECT t.id, t.title, t.destination, t.start_date, "
            + "t.end_date, t.description, t.created_by, t.budget FROM trips t ";

    // The members of several trips in one query: "= ANY(?)" takes an array of trip ids.
    private static final String SELECT_MEMBERS = "SELECT m.trip_id, m.user_id, "
            + UserNames.shownUsername("u") + " AS username, m.joined_at "
            + "FROM trip_members m JOIN users u ON u.id = m.user_id "
            + "WHERE m.trip_id = ANY(?) ORDER BY m.joined_at";

    @Override
    public Optional<Trip> findById(long tripId) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(SELECT_TRIP + "WHERE t.id = ?"))
        {
            statement.setLong(1, tripId);

            List<Trip.Builder> trips = readTrips(statement);
            if (trips.isEmpty())
            {
                return Optional.empty();
            }
            return Optional.of(withMembers(connection, trips).get(0));
        }
    }

    @Override
    public List<Trip> findByUser(long userId) throws SQLException
    {
        String sql = SELECT_TRIP + "JOIN trip_members m ON m.trip_id = t.id "
                + "WHERE m.user_id = ? ORDER BY t.start_date NULLS LAST, t.id";

        // Two queries in all, however many trips: the trips, then the members of all of them.
        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);

            return withMembers(connection, readTrips(statement));
        }
    }

    @Override
    public List<Trip> findByIds(List<Long> tripIds) throws SQLException
    {
        if (tripIds.isEmpty())
        {
            return List.of();
        }

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(SELECT_TRIP + "WHERE t.id = ANY(?)"))
        {
            statement.setArray(1, connection.createArrayOf("bigint", tripIds.toArray()));

            return withMembers(connection, readTrips(statement));
        }
    }

    @Override
    public List<Member> findMembers(long tripId) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection())
        {
            return findMembers(connection, List.of(tripId)).getOrDefault(tripId, List.of());
        }
    }

    @Override
    public TripMembership findMembership(long tripId, long userId) throws SQLException
    {
        // The LEFT JOIN keeps the trip row when the user is not a member, so one query tells
        // "no such trip" (no row) apart from "not a member" (a row without a member).
        String sql = "SELECT (m.user_id IS NOT NULL) AS member FROM trips t "
                + "LEFT JOIN trip_members m ON m.trip_id = t.id AND m.user_id = ? "
                + "WHERE t.id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);
            statement.setLong(2, tripId);

            try (ResultSet rs = statement.executeQuery())
            {
                if (!rs.next())
                {
                    return TripMembership.NO_TRIP;
                }
                return rs.getBoolean("member") ? TripMembership.MEMBER : TripMembership.NOT_MEMBER;
            }
        }
    }

    /** Reads trips and their members from a query. */
    private List<Trip.Builder> readTrips(PreparedStatement statement) throws SQLException
    {
        try (ResultSet rs = statement.executeQuery())
        {
            List<Trip.Builder> trips = new ArrayList<>();
            while (rs.next())
            {
                trips.add(toTripBuilder(rs));
            }
            return trips;
        }
    }

    // Adds the members to every trip with one query on the caller's connection.
    private List<Trip> withMembers(Connection connection, List<Trip.Builder> trips) throws SQLException
    {
        if (trips.isEmpty())
        {
            return List.of();
        }

        List<Long> ids = trips.stream().map(Trip.Builder::getId).toList();
        Map<Long, List<Member>> members = findMembers(connection, ids);

        List<Trip> result = new ArrayList<>();
        for (Trip.Builder trip : trips)
        {
            result.add(trip.addAllMembers(members.getOrDefault(trip.getId(), List.of())).build());
        }
        return result;
    }

    /** Reads the members of several trips in one query, grouped by trip. */
    private Map<Long, List<Member>> findMembers(Connection connection, List<Long> tripIds)
            throws SQLException
    {
        try (PreparedStatement statement = connection.prepareStatement(SELECT_MEMBERS))
        {
            statement.setArray(1, connection.createArrayOf("bigint", tripIds.toArray()));

            try (ResultSet rs = statement.executeQuery())
            {
                Map<Long, List<Member>> members = new HashMap<>();
                while (rs.next())
                {
                    Instant joinedAt = rs.getTimestamp("joined_at").toInstant();
                    members.computeIfAbsent(rs.getLong("trip_id"), id -> new ArrayList<>())
                            .add(Member.newBuilder()
                                    .setUserId(rs.getLong("user_id"))
                                    .setUsername(rs.getString("username"))
                                    .setJoinedAt(Timestamp.newBuilder()
                                            .setSeconds(joinedAt.getEpochSecond())
                                            .setNanos(joinedAt.getNano())
                                            .build())
                                    .build());
                }
                return members;
            }
        }
    }

    @Override
    public boolean isMember(long tripId, long userId) throws SQLException
    {
        String sql = "SELECT 1 FROM trip_members WHERE trip_id = ? AND user_id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, tripId);
            statement.setLong(2, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                return rs.next();
            }
        }
    }

    @Override
    public void addMember(long tripId, long userId) throws SQLException
    {
        String sql = "INSERT INTO trip_members (trip_id, user_id) VALUES (?, ?) "
                + "ON CONFLICT DO NOTHING";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, tripId);
            statement.setLong(2, userId);
            statement.executeUpdate();
        }
    }

    @Override
    public Trip update(long tripId, String title, String destination, String startDate,
                       String endDate, Double budget) throws SQLException
    {
        String sql = "UPDATE trips SET title = ?, destination = ?, start_date = ?, end_date = ?, budget = ? "
                + "WHERE id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, title);
            statement.setString(2, destination.isBlank() ? null : destination);
            statement.setDate(3, toDate(startDate));
            statement.setDate(4, toDate(endDate));
            if (budget == null)
            {
                statement.setNull(5, Types.NUMERIC);
            }
            else
            {
                statement.setBigDecimal(5, BigDecimal.valueOf(budget));
            }
            statement.setLong(6, tripId);
            statement.executeUpdate();
        }

        return findById(tripId).orElseThrow();
    }

    @Override
    public List<String> delete(long tripId) throws SQLException
    {
        try (Connection connection = DatabaseConnection.getConnection())
        {
            connection.setAutoCommit(false);
            try
            {
                // Read before the delete, which removes the attachment rows.
                List<String> storedFileNames = StoredFiles.inTrips(connection, "SELECT ?", tripId);

                try (PreparedStatement statement = connection.prepareStatement("DELETE FROM trips WHERE id = ?"))
                {
                    statement.setLong(1, tripId);
                    statement.executeUpdate();
                }

                connection.commit();
                return storedFileNames;
            }
            catch (SQLException e)
            {
                connection.rollback();
                throw e;
            }
        }
    }

    @Override
    public void setMemberBudget(long tripId, long userId, Double budget) throws SQLException
    {
        String sql = "UPDATE trip_members SET budget = ? WHERE trip_id = ? AND user_id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            if (budget == null)
            {
                statement.setNull(1, Types.NUMERIC);
            }
            else
            {
                statement.setBigDecimal(1, BigDecimal.valueOf(budget));
            }
            statement.setLong(2, tripId);
            statement.setLong(3, userId);
            statement.executeUpdate();
        }
    }

    // The members are added afterwards, for all trips at once (see withMembers).
    private Trip.Builder toTripBuilder(ResultSet rs) throws SQLException
    {
        Date start = rs.getDate("start_date");
        Date end = rs.getDate("end_date");

        Trip.Builder builder = Trip.newBuilder()
                .setId(rs.getLong("id"))
                .setTitle(rs.getString("title"))
                .setDestination(nullToEmpty(rs.getString("destination")))
                .setStartDate(start == null ? "" : start.toString())
                .setEndDate(end == null ? "" : end.toString())
                .setDescription(nullToEmpty(rs.getString("description")))
                .setCreatedBy(rs.getLong("created_by"));

        BigDecimal budget = rs.getBigDecimal("budget");
        if (budget != null)
        {
            builder.setBudget(budget.doubleValue());
        }
        return builder;
    }

    /** Parses a date, or returns null when none was given. */
    private Date toDate(String value)
    {
        if (value == null || value.isBlank())
        {
            return null;
        }
        return Date.valueOf(LocalDate.parse(value));
    }

    /** Protobuf strings cannot be null, so missing values become empty strings. */
    private String nullToEmpty(String value)
    {
        return value == null ? "" : value;
    }
}