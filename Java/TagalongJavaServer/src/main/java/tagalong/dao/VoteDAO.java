package tagalong.dao;

import tagalong.grpc.ActivityVotes;
import tagalong.grpc.VoteValue;

import java.sql.SQLException;
import java.util.List;
import java.util.Map;

/** Storage of activity votes. */
public interface VoteDAO {
    /** Sets the user's vote on an activity. */
    void setVote(long activityId, long userId, VoteValue value) throws SQLException;

    /** Removes the user's vote. */
    void removeVote(long activityId, long userId) throws SQLException;

    /** The vote totals of an activity and the current user's own vote. */
    ActivityVotes getVotes(long activityId, long currentUserId) throws SQLException;

    /** The votes of several activities with one query. Every id gets an entry, also without votes. */
    Map<Long, ActivityVotes> getVotes(List<Long> activityIds, long currentUserId) throws SQLException;
}
