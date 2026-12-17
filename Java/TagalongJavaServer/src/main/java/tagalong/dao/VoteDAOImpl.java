package tagalong.dao;

import tagalong.database.DatabaseConnection;
import tagalong.grpc.ActivityVotes;
import tagalong.grpc.VoteInfo;
import tagalong.grpc.VoteValue;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/** PostgreSQL implementation of VoteDAO. */
public class VoteDAOImpl implements VoteDAO
{
    @Override
    public void setVote(long activityId, long userId, VoteValue value) throws SQLException
    {
        String sql = "INSERT INTO votes (activity_id, user_id, value) VALUES (?, ?, ?) "
                + "ON CONFLICT (activity_id, user_id) DO UPDATE SET value = EXCLUDED.value";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, activityId);
            statement.setLong(2, userId);
            statement.setShort(3, (short) (value == VoteValue.VOTE_VALUE_UP ? 1 : -1));
            statement.executeUpdate();
        }
    }

    @Override
    public void removeVote(long activityId, long userId) throws SQLException
    {
        String sql = "DELETE FROM votes WHERE activity_id = ? AND user_id = ?";

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setLong(1, activityId);
            statement.setLong(2, userId);
            statement.executeUpdate();
        }
    }

    @Override
    public ActivityVotes getVotes(long activityId, long currentUserId) throws SQLException
    {
        return getVotes(List.of(activityId), currentUserId).get(activityId);
    }

    @Override
    public Map<Long, ActivityVotes> getVotes(List<Long> activityIds, long currentUserId)
            throws SQLException
    {
        // "= ANY(?)" takes an array, so a whole list of activities costs one query.
        String sql = "SELECT v.activity_id, v.user_id, " + UserNames.shownUsername("u") + " AS username, "
                + "v.value FROM votes v "
                + "JOIN users u ON u.id = v.user_id WHERE v.activity_id = ANY(?) ORDER BY v.id";

        // An entry per activity, also for activities nobody has voted for.
        Map<Long, ActivityVotes.Builder> results = new LinkedHashMap<>();
        for (long activityId : activityIds)
        {
            results.put(activityId, ActivityVotes.newBuilder().setActivityId(activityId));
        }
        if (activityIds.isEmpty())
        {
            return Map.of();
        }

        try (Connection connection = DatabaseConnection.getConnection();
             PreparedStatement statement = connection.prepareStatement(sql))
        {
            statement.setArray(1, connection.createArrayOf("bigint", activityIds.toArray()));

            try (ResultSet rs = statement.executeQuery())
            {
                while (rs.next())
                {
                    ActivityVotes.Builder result = results.get(rs.getLong("activity_id"));
                    long userId = rs.getLong("user_id");
                    VoteValue value = rs.getShort("value") == 1
                            ? VoteValue.VOTE_VALUE_UP
                            : VoteValue.VOTE_VALUE_DOWN;

                    if (value == VoteValue.VOTE_VALUE_UP)
                    {
                        result.setUpvotes(result.getUpvotes() + 1);
                    }
                    else
                    {
                        result.setDownvotes(result.getDownvotes() + 1);
                    }

                    if (userId == currentUserId)
                    {
                        result.setMyVote(value);
                    }

                    result.addVotes(VoteInfo.newBuilder()
                            .setUserId(userId)
                            .setUsername(rs.getString("username"))
                            .setValue(value));
                }
            }
        }

        Map<Long, ActivityVotes> votes = new LinkedHashMap<>();
        for (Map.Entry<Long, ActivityVotes.Builder> entry : results.entrySet())
        {
            ActivityVotes.Builder result = entry.getValue();
            votes.put(entry.getKey(), result.setScore(result.getUpvotes() - result.getDownvotes()).build());
        }
        return votes;
    }
}
