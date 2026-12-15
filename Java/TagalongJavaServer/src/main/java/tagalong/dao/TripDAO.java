package tagalong.dao;

import tagalong.grpc.Member;
import tagalong.grpc.Trip;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface TripDAO
{
    Trip create(long userId, String title, String destination,
                String startDate, String endDate, String description, Double budget) throws SQLException;

    Optional<Trip> findById(long tripId) throws SQLException;

    List<Trip> findByUser(long userId) throws SQLException;

    /** Several trips by id with two queries in all, in no particular order. Unknown ids are left out. */
    List<Trip> findByIds(List<Long> tripIds) throws SQLException;

    List<Member> findMembers(long tripId) throws SQLException;

    boolean isMember(long tripId, long userId) throws SQLException;

    /** Whether the trip exists and the user is a member, found with one query. */
    TripMembership findMembership(long tripId, long userId) throws SQLException;

    void addMember(long tripId, long userId) throws SQLException;

    /** Sets the member's own budget for the trip. A null budget clears it. */
    void setMemberBudget(long tripId, long userId, Double budget) throws SQLException;

    /** Replaces the trip's details, except the description, and returns the trip. */
    Trip update(long tripId, String title, String destination, String startDate,
                String endDate, Double budget) throws SQLException;

    /**
     * Deletes the trip. Everything that belongs to it goes with it (ON DELETE CASCADE).
     * Returns the names of the attachment files it had, which are not in the database.
     */
    List<String> delete(long tripId) throws SQLException;
}