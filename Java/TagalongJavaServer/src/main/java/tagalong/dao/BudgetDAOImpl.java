package tagalong.dao;

import java.math.BigDecimal;
import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.PersonalBudgetSummary;
import tagalong.grpc.ActivityExpense;

/** PostgreSQL implementation of BudgetDAO. */
public class BudgetDAOImpl implements BudgetDAO {

    @Override
    public PersonalBudgetSummary getBudgetSummary(long tripId, long userId) throws SQLException {
        String sql = "SELECT tm.budget, a.title, a.price_per_person " +
                "FROM trip_members tm " +
                "LEFT JOIN activities a ON a.trip_id = tm.trip_id " +
                // Only activities this member upvoted (value 1; -1 is a downvote).
                // The condition is in the join, not the WHERE, so the budget is still returned
                // when the member has voted for nothing.
                "AND EXISTS (" +
                    "SELECT 1 FROM votes v " +
                    "WHERE v.activity_id = a.id " +
                    "AND v.user_id = tm.user_id " +
                    "AND v.value = 1) " +
                "WHERE tm.trip_id = ? AND tm.user_id = ?";

        // The member's share of every expense on the trip that they are part of, whoever paid.
        // COALESCE gives 0 instead of NULL when they are part of no expenses.
        String expenseShareSql = "SELECT COALESCE(SUM(ep.share), 0) AS spent " +
                "FROM expenses e " +
                "JOIN expense_participants ep ON ep.expense_id = e.id " +
                "WHERE e.trip_id = ? AND ep.user_id = ?";

        PersonalBudgetSummary.Builder summary = PersonalBudgetSummary.newBuilder();
        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql);
                PreparedStatement expenseShareStatement = connection.prepareStatement(expenseShareSql)) {
            expenseShareStatement.setLong(1, tripId);
            expenseShareStatement.setLong(2, userId);
            try (ResultSet resultSet = expenseShareStatement.executeQuery()) {
                resultSet.next();
                summary.setExpenseShare(resultSet.getBigDecimal("spent").doubleValue());
            }

            statement.setLong(1, tripId);
            statement.setLong(2, userId);
            try (ResultSet resultSet = statement.executeQuery()) {
                while (resultSet.next()) {
                    // NULL means no budget; getDouble would turn it into 0, which is a valid budget.
                    BigDecimal budget = resultSet.getBigDecimal("budget");
                    if (budget != null) {
                        summary.setTripBudget(budget.doubleValue());
                    }

                    String title = resultSet.getString("title");
                    if (title != null) {
                        double pricePerPerson = resultSet.getDouble("price_per_person");
                        summary.addRegisteredActivityExpenses(
                                ActivityExpense.newBuilder()
                                        .setTitle(title)
                                        .setPrice(pricePerPerson)
                                        .build());
                    }

                }
            }
        }

        return summary.build();
    }

}
