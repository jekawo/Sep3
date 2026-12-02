package tagalong.dao;

import java.sql.SQLException;

import tagalong.grpc.BudgetSummary;

public interface BudgetDAO
{
    BudgetSummary getBudgetSummary(long tripId, long userId) throws SQLException;
}