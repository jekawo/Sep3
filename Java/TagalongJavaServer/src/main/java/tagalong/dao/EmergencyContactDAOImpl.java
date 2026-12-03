package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.EmergencyContact;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.SQLException;

public class EmergencyContactDAOImpl implements EmergencyContactDAO
{
    @Override
    public EmergencyContact create(long userId, String name, String phone, String relation)
            throws SQLException
    {
        String sql = "INSERT INTO emergency_contacts (user_id, name, phone, relation) "
                + "VALUES (?, ?, ?, ?)";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);
            statement.setString(2, name);
            statement.setString(3, phone);
            statement.setString(4, relation.isEmpty() ? null : relation);
            statement.executeUpdate();

            return EmergencyContact.newBuilder()
                    .setUserId(userId)
                    .setName(name)
                    .setPhone(phone)
                    .setRelation(relation)
                    .build();
        }
    }
}