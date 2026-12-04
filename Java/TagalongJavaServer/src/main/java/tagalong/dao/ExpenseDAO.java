package tagalong.dao;

import tagalong.grpc.Expense;
import tagalong.grpc.CreateExpenseRequest;
import tagalong.grpc.UpdateExpenseRequest;

import java.math.BigDecimal;
import java.sql.SQLException;
import java.util.List;
import java.util.Map;
import java.util.Optional;

public interface ExpenseDAO
{
  // The request must already be validated (date format, members, split type) and the shares add up to the total
  // The DAO saves what is given and doesn't check it
  Expense create(CreateExpenseRequest request, BigDecimal total,
      Map<Long, BigDecimal> shares) throws SQLException;

  Optional<Expense> findById(long expenseId) throws SQLException;

  List<Expense> findByTrip(long tripId) throws SQLException;

  Expense update(UpdateExpenseRequest request, BigDecimal total, Map<Long, BigDecimal> shares) throws SQLException;

  boolean delete(long expenseId) throws SQLException;
}
