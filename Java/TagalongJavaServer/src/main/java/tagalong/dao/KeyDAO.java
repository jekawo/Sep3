package tagalong.dao;

import tagalong.grpc.TripKey;
import tagalong.grpc.TripKeyRecipient;
import tagalong.grpc.UserKeys;

import java.sql.SQLException;
import java.util.List;
import java.util.Optional;

public interface KeyDAO
{
    // Empty if the user does not exist.
    Optional<UserKeys> findUserKeys(long userId) throws SQLException;

    void setUserKeysIfNone(long userId, UserKeys keys) throws SQLException;

    Optional<TripKey> findTripKey(long tripId, long userId) throws SQLException;

    // The members of the trip and the people with an open invite to it.
    List<TripKeyRecipient> findRecipients(long tripId) throws SQLException;

    // False, saving nothing, if the trip already has a key.
    boolean createTripKeys(long tripId, List<TripKey> keys) throws SQLException;

    void saveTripKeys(List<TripKey> keys) throws SQLException;

    List<TripKey> findServerWrapped(long userId) throws SQLException;

    void replaceServerWrapped(TripKey key) throws SQLException;
}
