package tagalong.dao;

import java.sql.Connection;
import java.sql.Date;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Types;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.BudgetSummary;

public class BudgetDAOImpl implements BudgetDAO {

    @Override
    public BudgetSummary getBudgetSummary(long tripId) throws SQLException {
        String sql = "Select * from trip_members tm where tm.trip_id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
                PreparedStatement statement = connection.prepareStatement(sql)) {
            statement.setLong(1, tripId);
        }

        throw new UnsupportedOperationException("Unimplemented method 'getBudgetSummary'");
    }

}
