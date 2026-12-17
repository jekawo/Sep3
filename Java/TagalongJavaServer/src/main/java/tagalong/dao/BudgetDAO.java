package tagalong.dao;

import java.sql.SQLException;

import tagalong.grpc.PersonalBudgetSummary;

/** Reads budget figures. */
public interface BudgetDAO
{
    /** The user's budget, planned activity costs and expense shares for a trip. */
    PersonalBudgetSummary getBudgetSummary(long tripId, long userId) throws SQLException;
}