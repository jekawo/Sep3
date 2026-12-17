package tagalong.dao;

import tagalong.grpc.TripKey;
import tagalong.grpc.TripKeyRecipient;
import tagalong.grpc.UserKeys;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

/** Storage of users' wrapped keys and trip key copies. The data server never sees a key in readable form. */
public interface KeyDAO
{
    // Empty if the user does not exist.
    Optional<UserKeys> findUserKeys(long userId) throws SQLException;

    /** Saves a user's keys unless the user already has some. */
    void setUserKeysIfNone(long userId, UserKeys keys) throws SQLException;

    /** The user's copy of a trip's key. */
    Optional<TripKey> findTripKey(long tripId, long userId) throws SQLException;

    // The members of the trip and the people with an open invite to it.
    List<TripKeyRecipient> findRecipients(long tripId) throws SQLException;

    // False, saving nothing, if the trip already has a key.
    boolean createTripKeys(long tripId, List<TripKey> keys) throws SQLException;

    /** Saves or replaces copies of trip keys. */
    void saveTripKeys(List<TripKey> keys) throws SQLException;

    /** The user's copies that are still encrypted with the server key. */
    List<TripKey> findServerWrapped(long userId) throws SQLException;

    /** Replaces a server-encrypted copy with one encrypted for the user. */
    void replaceServerWrapped(TripKey key) throws SQLException;
}
