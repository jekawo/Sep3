
package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.EmergencyContact;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/** PostgreSQL implementation of EmergencyContactDAO. */
public class EmergencyContactDAOImpl implements EmergencyContactDAO
{
    @Override
    public EmergencyContact create(
        long userId, String name, String phone, String relation)
            throws SQLException
    {
        String sql = "INSERT INTO emergency_contacts " +
            "(user_id, name, phone, relation) VALUES (?, ?, ?, ?)";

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

    @Override
    public List<ParticipantEmergencyContacts> findByTrip(
        long tripId, long requestingUserId) throws SQLException
    {
        String sql = """
                SELECT
                    u.id AS user_id,
                    u.username,
                    ec.name AS contact_name,
                    ec.phone,
                    ec.relation
                FROM trip_members tm
                INNER JOIN users u
                    ON tm.user_id = u.id
                LEFT JOIN emergency_contacts ec
                    ON u.id = ec.user_id
                WHERE tm.trip_id = ?
                  AND u.deleted_at IS NULL
                  AND EXISTS (
                      SELECT 1
                      FROM trip_members requester
                      WHERE requester.trip_id = tm.trip_id
                        AND requester.user_id = ?
                  )
                ORDER BY u.id, ec.created_at, ec.phone
                """;

        try (Connection connection = DatabaseConnection.getConnection();
            PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, tripId);
            statement.setLong(2, requestingUserId);

            try (ResultSet rs = statement.executeQuery())
            {
                Map<Long, ParticipantEmergencyContacts> participants =
                    new LinkedHashMap<>();

                while (rs.next())
                {
                    long userId = rs.getLong("user_id");
                    String username = rs.getString("username");

                    ParticipantEmergencyContacts participant =
                        participants.computeIfAbsent(
                            userId,
                            id -> new ParticipantEmergencyContacts(
                                id,
                                username,
                                new ArrayList<>()
                            )
                        );

                    String phone = rs.getString("phone");

                    if (phone != null)
                    {
                        String relation = rs.getString("relation");

                        EmergencyContact contact =
                            EmergencyContact.newBuilder()
                                .setUserId(userId)
                                .setName(rs.getString("contact_name"))
                                .setPhone(phone)
                                .setRelation(
                                    relation == null ? "" : relation)
                                .build();

                        participant.contacts().add(contact);
                    }
                }

                return new ArrayList<>(participants.values());
            }
        }
    }

    @Override
    public List<EmergencyContact> findByUser(long userId) throws SQLException
    {
        String sql = """
                SELECT name, phone, relation
                FROM emergency_contacts
                WHERE user_id = ?
                ORDER BY created_at, phone
                """;

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);

            try (ResultSet rs = statement.executeQuery())
            {
                List<EmergencyContact> contacts = new ArrayList<>();

                while (rs.next())
                {
                    String relation = rs.getString("relation");

                    contacts.add(EmergencyContact.newBuilder()
                        .setUserId(userId)
                        .setName(rs.getString("name"))
                        .setPhone(rs.getString("phone"))
                        .setRelation(relation == null ? "" : relation)
                        .build());
                }

                return contacts;
            }
        }
    }

    @Override
    public Optional<EmergencyContact> update(
        long userId, String currentPhone, String name, String phone, String relation)
            throws SQLException
    {
        String sql = """
                UPDATE emergency_contacts
                SET name = ?, phone = ?, relation = ?
                WHERE user_id = ? AND phone = ?
                """;

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setString(1, name);
            statement.setString(2, phone);
            statement.setString(3, relation.isEmpty() ? null : relation);
            statement.setLong(4, userId);
            statement.setString(5, currentPhone);

            if (statement.executeUpdate() == 0)
            {
                return Optional.empty();
            }

            return Optional.of(EmergencyContact.newBuilder()
                    .setUserId(userId)
                    .setName(name)
                    .setPhone(phone)
                    .setRelation(relation)
                    .build());
        }
    }

    @Override
    public boolean delete(long userId, String phone) throws SQLException
    {
        String sql = "DELETE FROM emergency_contacts WHERE user_id = ? AND phone = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, userId);
            statement.setString(2, phone);

            return statement.executeUpdate() > 0;
        }
    }
}
