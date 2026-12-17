package tagalong.server;

import io.grpc.Status;
import tagalong.dao.TripDAO;

import java.sql.SQLException;

/** Shared check that a user is a member of a trip. */
public class TripAccess {
    private final TripDAO tripDAO;

    public TripAccess(TripDAO tripDAO){
        this.tripDAO = tripDAO;
    }

    /** Throws NOT_FOUND when the trip does not exist and PERMISSION_DENIED when the user is not a member. */
    public void checkMember(long tripId, long userId) throws SQLException{
        // One query answers both questions, so a check costs a single round trip to the database.
        switch (tripDAO.findMembership(tripId, userId)) {
            case NO_TRIP -> throw Status.NOT_FOUND.withDescription("The trip does not exist").asRuntimeException();
            case NOT_MEMBER -> throw Status.PERMISSION_DENIED
                    .withDescription("You are not a member of this trip")
                    .asRuntimeException();
            case MEMBER -> { }
        }
    }
}
