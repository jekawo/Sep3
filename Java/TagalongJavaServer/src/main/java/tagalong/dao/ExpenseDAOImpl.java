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

/** PostgreSQL implementation of ExpenseDAO. */
public class ExpenseDAOImpl implements ExpenseDAO
{

  private static final String SELECT_EXPENSE =
      "SELECT e.id, e.trip_id, e.title, e.amount, e.split_type, e.expense_date, e.paid_by, "
          + "e.created_by, " + UserNames.shownUsername("u") + " AS paid_by_name, "
          + "(e.updated_at IS NOT NULL) AS edited, "
          + "(u.deleted_at IS NOT NULL) AS paid_by_deleted, (c.deleted_at IS NOT NULL) AS created_by_deleted "
          + "FROM expenses e JOIN users u ON u.id = e.paid_by JOIN users c ON c.id = e.created_by ";

  private static final String SELECT_PARTICIPANTS =
      "SELECT p.user_id, p.share, " + UserNames.shownUsername("u") + " AS name FROM expense_participants p JOIN users "
          + "u ON u.id = p.user_id WHERE p.expense_id = ? ORDER BY name";

  @Override public Expense create(CreateExpenseRequest request,
      BigDecimal total, Map<Long, BigDecimal> shares) throws SQLException
  {
    String expenseSql =
        "INSERT INTO expenses (trip_id, title, amount, split_type, "
            + "expense_date, paid_by, created_by) VALUES (?, ?, ?, ?, ?, ?, ?) RETURNING id";
    String participantSql = "INSERT INTO expense_participants (expense_id, user_id, share) VALUES (?, ?, ?)";

    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);
      try
      {
        long expenseId;
        try (PreparedStatement statement = connection.prepareStatement(
            expenseSql))
        {
          statement.setLong(1, request.getTripId());
          statement.setString(2, request.getTitle().trim());
          statement.setBigDecimal(3, total);
          statement.setString(4, toDbSplitType(request.getSplitType()));
          statement.setObject(5, LocalDate.parse(request.getDate()),
              Types.DATE);
          statement.setLong(6, request.getPaidBy());
          statement.setLong(7, request.getRequestingUserId());
          try (ResultSet rs = statement.executeQuery())
          {
            rs.next();
            expenseId = rs.getLong("id");
          }
        }

        try (PreparedStatement statement = connection.prepareStatement(
            participantSql))
        {
          for (Map.Entry<Long, BigDecimal> entry : shares.entrySet())
          {
            statement.setLong(1, expenseId);
            statement.setLong(2, entry.getKey());
            statement.setBigDecimal(3, entry.getValue());
            statement.addBatch();
          }
          statement.executeBatch();
        }

        connection.commit();

        // Read it back, so the answer includes the participant list.
        return findById(expenseId).orElseThrow();
      }
      catch (SQLException e)
      {
        connection.rollback();
        throw e;
      }
    }
  }

  @Override public Optional<Expense> findById(long expenseId)
      throws SQLException
  {
    String sql = SELECT_EXPENSE + "WHERE e.id = ?";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, expenseId);

      try (ResultSet rs = statement.executeQuery())
      {
        if (rs.next())
        {
          Expense.Builder builder = toExpenseBuilder(rs);
          builder.addAllParticipants(findParticipants(connection, expenseId));
          return Optional.of(builder.build());
        }
        return Optional.empty();
      }
    }
  }

  @Override public List<Expense> findByTrip(long tripId) throws SQLException
  {
    String sql = SELECT_EXPENSE
        + "WHERE e.trip_id = ? ORDER BY e.expense_date DESC, e.id DESC";

    try (Connection connection = DatabaseConnection.getConnection();
        PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);

      List<Expense.Builder> builders = new ArrayList<>();
      try (ResultSet rs = statement.executeQuery())
      {
        while (rs.next())
        {
          builders.add(toExpenseBuilder(rs));
        }
      }

      // The participants of every expense on the trip with one query, instead of one per expense.
      Map<Long, List<ExpenseParticipant>> participants =
          findParticipantsForTrip(connection, tripId);

      List<Expense> expenses = new ArrayList<>();
      for (Expense.Builder builder : builders)
      {
        expenses.add(builder
            .addAllParticipants(participants.getOrDefault(builder.getId(), List.of()))
            .build());
      }
      return expenses;
    }
  }

  /** Reads the shares of all a trip's expenses in one query, grouped by expense. */
  private Map<Long, List<ExpenseParticipant>> findParticipantsForTrip(
      Connection connection, long tripId) throws SQLException
  {
    String sql = "SELECT p.expense_id, p.user_id, p.share, " + UserNames.shownUsername("u") + " AS name "
        + "FROM expense_participants p JOIN expenses e ON e.id = p.expense_id "
        + "JOIN users u ON u.id = p.user_id WHERE e.trip_id = ? ORDER BY name";

    try (PreparedStatement statement = connection.prepareStatement(sql))
    {
      statement.setLong(1, tripId);

      try (ResultSet rs = statement.executeQuery())
      {
        Map<Long, List<ExpenseParticipant>> participants = new HashMap<>();
        while (rs.next())
        {
          participants.computeIfAbsent(rs.getLong("expense_id"), id -> new ArrayList<>())
              .add(ExpenseParticipant.newBuilder().setUserId(rs.getLong("user_id"))
                  .setName(rs.getString("name"))
                  .setShare(rs.getBigDecimal("share").doubleValue()).build());
        }
        return participants;
      }
    }
  }

  @Override public Expense update(UpdateExpenseRequest request,
      BigDecimal total, Map<Long, BigDecimal> shares) throws SQLException
  {
    String expenseSql =
        "UPDATE expenses SET title = ?, amount = ?, "
            + "split_type = ?, expense_date = ?, paid_by = ?, "
            + "updated_at = CURRENT_TIMESTAMP WHERE id = ?";

    String deleteParticipantSql =
        "DELETE FROM expense_participants WHERE expense_id = ?";

    String participantSql =
        "INSERT INTO expense_participants (expense_id, user_id, share) "
            + "VALUES (?, ?, ?)";

    long expenseId = request.getExpenseId();

    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);

      try
      {
        try (PreparedStatement statement = connection.prepareStatement(
            expenseSql))
        {
          statement.setString(1, request.getTitle().trim());
          statement.setBigDecimal(2, total);
          statement.setString(3, toDbSplitType(request.getSplitType()));
          statement.setObject(4, LocalDate.parse(request.getDate()),
              Types.DATE);
          statement.setLong(5, request.getPaidBy());
          statement.setLong(6, expenseId);

          if (statement.executeUpdate() == 0)
          {
            throw new SQLException("Expense not found");
          }
        }

        try (PreparedStatement statement = connection.prepareStatement(
            deleteParticipantSql))
        {
          statement.setLong(1, expenseId);
          statement.executeUpdate();
        }

        try (PreparedStatement statement = connection.prepareStatement(
            participantSql))
        {
          for (Map.Entry<Long, BigDecimal> entry : shares.entrySet())
          {
            statement.setLong(1, expenseId);
            statement.setLong(2, entry.getKey());
            statement.setBigDecimal(3, entry.getValue());
            statement.addBatch();
          }

          statement.executeBatch();
        }

        connection.commit();
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }

    return findById(expenseId).orElseThrow();
  }

  @Override public boolean delete(long expenseId) throws SQLException
  {
    String deleteParticipantSql =
        "DELETE FROM expense_participants WHERE expense_id = ?";

    String expenseSql =
        "DELETE FROM expenses WHERE id = ?";

    try (Connection connection = DatabaseConnection.getConnection())
    {
      connection.setAutoCommit(false);

      try
      {
        try (PreparedStatement statement =
            connection.prepareStatement(deleteParticipantSql))
        {
          statement.setLong(1, expenseId);
          statement.executeUpdate();
        }

        int affectedRows;

        try (PreparedStatement statement =
            connection.prepareStatement(expenseSql))
        {
          statement.setLong(1, expenseId);
          affectedRows = statement.executeUpdate();
        }

        if (affectedRows == 0)
        {
          connection.rollback();
          return false;
        }

        connection.commit();
        return true;
      }
      catch (SQLException | RuntimeException e)
      {
        connection.rollback();
        throw e;
      }
    }
  }

  /** The split type as stored in the database. */
  private String toDbSplitType(SplitType splitType)
  {
    switch (splitType)
    {
      case SPLIT_TYPE_TOTAL ->
      {
        return "TOTAL";
      }
      case SPLIT_TYPE_PER_PERSON ->
      {
        return "PER_PERSON";
      }
      default ->
      {
        throw new IllegalArgumentException(
            "Unsupported split type: " + splitType);
      }
    }
  }

  /** Reads the shares of one expense. */
  private List<ExpenseParticipant> findParticipants(Connection connection,
      long expenseId) throws SQLException
  {
    try (PreparedStatement statement = connection.prepareStatement(
        SELECT_PARTICIPANTS))
    {
      statement.setLong(1, expenseId);

      try (ResultSet rs = statement.executeQuery())
      {
        List<ExpenseParticipant> participants = new ArrayList<>();
        while (rs.next())
        {
          participants.add(
              ExpenseParticipant.newBuilder().setUserId(rs.getLong("user_id"))
                  .setName(rs.getString("name"))
                  .setShare(rs.getBigDecimal("share").doubleValue()).build());
        }
        return participants;
      }
    }
  }

  /** Builds an expense, without participants, from the current row. */
  private Expense.Builder toExpenseBuilder(ResultSet rs) throws SQLException
  {
    Expense.Builder builder = Expense.newBuilder().setId(rs.getLong("id"))
        .setTripId(rs.getLong("trip_id")).setPaidBy(rs.getLong("paid_by"))
        .setCreatedBy(rs.getLong("created_by")).setTitle(rs.getString("title"))
        .setPaidByName(rs.getString("paid_by_name"))
        .setAmount(rs.getBigDecimal("amount").doubleValue())
        .setSplitType(fromDbSplitType(rs.getString("split_type")))
        .setDate(rs.getObject("expense_date", LocalDate.class).toString())
        .setEdited(rs.getBoolean("edited"))
        .setPaidByDeleted(rs.getBoolean("paid_by_deleted"))
        .setCreatedByDeleted(rs.getBoolean("created_by_deleted"));
    return builder;
  }

  /** The split type read from the database. */
  private SplitType fromDbSplitType(String splitType)
  {
    switch (splitType)
    {
      case "TOTAL" ->
      {
        return SplitType.SPLIT_TYPE_TOTAL;
      }
      case "PER_PERSON" ->
      {
        return SplitType.SPLIT_TYPE_PER_PERSON;
      }
      default ->
      {
        throw new IllegalArgumentException(
            "Unsupported split type: " + splitType);
      }
    }
  }
}
