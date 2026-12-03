package tagalong.dao;

import java.sql.SQLException;

import tagalong.grpc.PersonalBudgetSummary;

public interface BudgetDAO
{
    PersonalBudgetSummary getBudgetSummary(long tripId, long userId) throws SQLException;
}