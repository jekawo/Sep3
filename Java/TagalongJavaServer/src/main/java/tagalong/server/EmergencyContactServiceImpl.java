package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.EmergencyContactDAO;
import tagalong.grpc.AddEmergencyContactRequest;
import tagalong.grpc.DeleteEmergencyContactRequest;
import tagalong.grpc.EmergencyContact;
import tagalong.grpc.EmergencyContactServiceGrpc;
import tagalong.grpc.GetMyEmergencyContactsRequest;
import tagalong.grpc.GetMyEmergencyContactsResponse;
import tagalong.grpc.GetTripEmergencyContactsRequest;
import tagalong.grpc.GetTripEmergencyContactsResponse;
import tagalong.grpc.UpdateEmergencyContactRequest;

import java.sql.SQLException;
import java.util.regex.Pattern;

/** gRPC service for emergency contacts. */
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

        String error = validate(name, phone, relation);
        if (error != null) {
            responseObserver.onError(invalid(error));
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
                        .withDescription("The user does not exist")
                        .asRuntimeException());
            }
            else if (UNIQUE_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("The emergency contact already exists")
                        .asRuntimeException());
            }
            else {
                e.printStackTrace();
                responseObserver.onError(Status.INTERNAL
                        .withDescription("Database error")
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
                invalid("Invalid trip or user id"));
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
                            "You do not have access to this trip")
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
                    .withDescription("Database error")
                    .asRuntimeException());
        }
    }

    @Override
    public void getMyEmergencyContacts(
        GetMyEmergencyContactsRequest request,
        StreamObserver<GetMyEmergencyContactsResponse> responseObserver) {

        long userId = request.getRequestingUserId();

        if (userId <= 0) {
            responseObserver.onError(invalid("Invalid user id"));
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
                    .withDescription("Database error")
                    .asRuntimeException());
        }
    }

    @Override
    public void updateEmergencyContact(UpdateEmergencyContactRequest request,
                                       StreamObserver<EmergencyContact> responseObserver) {
        String name = request.getName().trim();
        String phone = request.getPhone().replace(" ", "");
        String relation = request.getRelation().trim();

        String error = validate(name, phone, relation);
        if (error != null) {
            responseObserver.onError(invalid(error));
            return;
        }

        try {
            var contact = emergencyContactDAO.update(
                    request.getRequestingUserId(),
                    request.getCurrentPhone().replace(" ", ""),
                    name, phone, relation);

            if (contact.isEmpty()) {
                responseObserver.onError(contactNotFound());
                return;
            }

            responseObserver.onNext(contact.get());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            if (UNIQUE_VIOLATION.equals(e.getSQLState())) {
                responseObserver.onError(Status.ALREADY_EXISTS
                        .withDescription("The emergency contact already exists")
                        .asRuntimeException());
            }
            else {
                e.printStackTrace();
                responseObserver.onError(Status.INTERNAL
                        .withDescription("Database error")
                        .asRuntimeException());
            }
        }
    }

    @Override
    public void deleteEmergencyContact(DeleteEmergencyContactRequest request,
                                       StreamObserver<Empty> responseObserver) {
        try {
            boolean deleted = emergencyContactDAO.delete(
                    request.getRequestingUserId(),
                    request.getPhone().replace(" ", ""));

            if (!deleted) {
                responseObserver.onError(contactNotFound());
                return;
            }

            responseObserver.onNext(Empty.getDefaultInstance());
            responseObserver.onCompleted();
        }
        catch (SQLException e) {
            e.printStackTrace();
            responseObserver.onError(Status.INTERNAL
                    .withDescription("Database error")
                    .asRuntimeException());
        }
    }

    /** null when the contact is valid, otherwise what is wrong. */
    private static String validate(String name, String phone, String relation) {
        if (name.isEmpty() || name.length() > MAX_NAME) {
            return "Name must be 1-" + MAX_NAME + " characters";
        }
        if (!PHONE.matcher(phone).matches()) {
            return "Phone number must have 8-15 digits";
        }
        if (relation.length() > MAX_RELATION) {
            return "Relation must be at most " + MAX_RELATION + " characters";
        }
        return null;
    }

    /** A NOT_FOUND error for a missing contact. */
    private StatusRuntimeException contactNotFound() {
        return Status.NOT_FOUND.withDescription("The emergency contact does not exist").asRuntimeException();
    }

    /** An INVALID_ARGUMENT error with the message. */
    private StatusRuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }
}