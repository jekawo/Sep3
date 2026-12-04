package tagalong.dao;

import tagalong.grpc.ActivityVotes;
import tagalong.grpc.VoteValue;

import java.sql.SQLException;
import java.util.List;
import java.util.Map;

public interface VoteDAO {
    void setVote(long activityId, long userId, VoteValue value) throws SQLException;

    void removeVote(long activityId, long userId) throws SQLException;

    ActivityVotes getVotes(long activityId, long currentUserId) throws SQLException;

    /** The votes of several activities with one query. Every id gets an entry, also without votes. */
    Map<Long, ActivityVotes> getVotes(List<Long> activityIds, long currentUserId) throws SQLException;
}
