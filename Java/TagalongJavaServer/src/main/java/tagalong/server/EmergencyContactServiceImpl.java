package tagalong.server;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.EmergencyContactDAO;
import tagalong.grpc.AddEmergencyContactRequest;
import tagalong.grpc.EmergencyContact;
import tagalong.grpc.EmergencyContactServiceGrpc;

import java.sql.SQLException;
import java.util.regex.Pattern;

public class EmergencyContactServiceImpl extends EmergencyContactServiceGrpc.EmergencyContactServiceImplBase {

    private static final String FOREIGN_KEY_VIOLATION = "23503";
    private static final String UNIQUE_VIOLATION = "23505";
    private static final int MAX_NAME = 100;
    private static final int MAX_RELATION = 50;
    private static final Pattern PHONE = Pattern.compile("\\+?[0-9]{8,15}");
    private final EmergencyContactDAO emergencyContactDAO;

    public EmergencyContactServiceImpl(EmergencyContactDAO emergencyContactDAO) {
        this.emergencyContactDAO = emergencyContactDAO;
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

    private StatusRuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }
}