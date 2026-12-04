package tagalong.dao;

/** What one query finds out about a user and a trip. */
public enum TripMembership
{
    /** The trip does not exist. */
    NO_TRIP,
    /** The trip exists, but the user is not a member. */
    NOT_MEMBER,
    /** The user is a member of the trip. */
    MEMBER
}
