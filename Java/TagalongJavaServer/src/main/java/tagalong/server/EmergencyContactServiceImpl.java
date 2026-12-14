package tagalong.server;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.EmergencyContactDAO;
import tagalong.grpc.AddEmergencyContactRequest;
import tagalong.grpc.EmergencyContact;
import tagalong.grpc.EmergencyContactServiceGrpc;
import tagalong.grpc.GetMyEmergencyContactsRequest;
import tagalong.grpc.GetMyEmergencyContactsResponse;
import tagalong.grpc.GetTripEmergencyContactsRequest;
import tagalong.grpc.GetTripEmergencyContactsResponse;

import java.sql.SQLException;
import java.util.regex.Pattern;

public class EmergencyContactServiceImpl extends EmergencyContactServiceGrpc.EmergencyContactServiceImplBase {

    private static final String FOREIGN_KEY_VIOLATION = "23503";
    private static final String UNIQUE_VIOLATION = "23505";
    private static final int MAX_NAME = 100;
    private static final int MAX_RELATION = 50;
    private static final Pattern PHONE = Pattern.compile("\\+?[0-9]{8,15}");
    private final EmergencyContactDAO emergencyContactDAO;
    private final TripAccess tripAccess;

    public EmergencyContactServiceImpl(
        EmergencyContactDAO emergencyContactDAO,
        TripAccess tripAccess) {
        this.emergencyContactDAO = emergencyContactDAO;
        this.tripAccess = tripAccess;
    }

    @Override
    public void addEmergencyContact(AddEmergencyContactRequest request,
                                    StreamObserver<EmergencyContact> responseObserver) {
        String name = request.getName().trim();
        String phone = request.getPhone().replace(" ", "");
        String relation = request.getRelation().trim();

        if (name.isEmpty() || name.length() > MAX_NAME) {
            responseObserver.onError(invalid("Navn skal være 1-" + MAX_NAME + " tegn"));
            return;
        }
        if (!PHONE.matcher(phone).matches()) {
            responseObserver.onError(invalid("Telefonnummer skal have 8-15 cifre"));
            return;
        }
        if (relation.length() > MAX_RELATION) {
            responseObserver.onError(invalid("Relation må højst være " + MAX_RELATION + " tegn"));
            return;
        }

        try {
            EmergencyContact contact = emergencyContactDAO.create(
                    request.getRequestingUserId(), name, phone, relation);
            responseObserver.onNext(contact);
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            if (FOREIGN_KEY_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.NOT_FOUND
                        .withDescription("Bruger findes ikke")
                        .asRuntimeException());
            }
            else if (UNIQUE_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("Nødkontakten findes allerede")
                        .asRuntimeException());
            }
            else {
                e.printStackTrace();
                responseObserver.onError(Status.INTERNAL
                        .withDescription("Databasefejl")
                        .asRuntimeException());
            }
        }
    }

    @Override
    public void getTripEmergencyContacts(
        GetTripEmergencyContactsRequest request,
        StreamObserver<GetTripEmergencyContactsResponse> responseObserver) {

        long tripId = request.getTripId();
        long requestingUserId = request.getRequestingUserId();

        if (tripId <= 0 || requestingUserId <= 0) {
            responseObserver.onError(
                invalid("Ugyldigt rejse- eller bruger-ID"));
            return;
        }

        try {
            tripAccess.checkMember(tripId, requestingUserId);

            var participants = emergencyContactDAO.findByTrip(
                tripId, requestingUserId);

            // A valid trip member should appear in the result.
            // An empty result can mean that access was revoked
            // between the membership check and the SQL query.
            if (participants.isEmpty()) {
                responseObserver.onError(
                    Status.PERMISSION_DENIED
                        .withDescription(
                            "Du har ikke adgang til denne rejse")
                        .asRuntimeException());
                return;
            }

            GetTripEmergencyContactsResponse.Builder response =
                GetTripEmergencyContactsResponse.newBuilder()
                    .setTripId(tripId);

            for (var participant : participants) {
                var grpcParticipant =
                    tagalong.grpc.ParticipantEmergencyContacts.newBuilder()
                        .setUserId(participant.userId())
                        .setUsername(participant.username())
                        .addAllContacts(participant.contacts())
                        .build();

                response.addParticipants(grpcParticipant);
            }

            responseObserver.onNext(response.build());
            responseObserver.onCompleted();

        } catch (StatusRuntimeException e) {
            responseObserver.onError(e);

        } catch (SQLException e) {
            e.printStackTrace();

            responseObserver.onError(
                Status.INTERNAL
                    .withDescription("Databasefejl")
                    .asRuntimeException());
        }
    }

    @Override
    public void getMyEmergencyContacts(
        GetMyEmergencyContactsRequest request,
        StreamObserver<GetMyEmergencyContactsResponse> responseObserver) {

        long userId = request.getRequestingUserId();

        if (userId <= 0) {
            responseObserver.onError(invalid("Ugyldigt bruger-ID"));
            return;
        }

        try {
            var contacts = emergencyContactDAO.findByUser(userId);

            responseObserver.onNext(GetMyEmergencyContactsResponse.newBuilder()
                    .addAllContacts(contacts)
                    .build());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            e.printStackTrace();
            responseObserver.onError(Status.INTERNAL
                    .withDescription("Databasefejl")
                    .asRuntimeException());
        }
    }

    private StatusRuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }
}