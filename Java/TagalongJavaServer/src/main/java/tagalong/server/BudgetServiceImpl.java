package tagalong.server;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.BudgetDAO;
import tagalong.grpc.BudgetServiceGrpc.*;
import tagalong.grpc.PersonalBudgetSummary;
import tagalong.grpc.PersonalBudgetSummaryRequest;

import java.sql.SQLException;

/** gRPC service for a member's budget figures. */
public class BudgetServiceImpl extends BudgetServiceImplBase {
    private final BudgetDAO budgetDao;
    private final TripAccess tripAccess;

    public BudgetServiceImpl(BudgetDAO budgetDAO, TripAccess tripAccess) {
        this.budgetDao = budgetDAO;
        this.tripAccess = tripAccess;
    }

    @Override
    public void getPersonalBudgetSummary(PersonalBudgetSummaryRequest request, StreamObserver<PersonalBudgetSummary> responseObserver) {
        var tripId = request.getTripId();
        var userId = request.getUser();
        if (tripId <= 0) {
            responseObserver.onError(invalid("A trip is required to find the data"));
            return;
        }
        if (userId <= 0) {
            responseObserver.onError(invalid("A user is required to find the data"));
            return;
        }
        try {
            tripAccess.checkMember(tripId, userId);
            var summary = budgetDao.getBudgetSummary(tripId, userId);
            responseObserver.onNext(summary);
            responseObserver.onCompleted();
            return;
        } catch (StatusRuntimeException ex) {
            responseObserver.onError(ex);
        } catch (SQLException e) {
            responseObserver.onError(internalError(e));
        }
    }

    /** An INVALID_ARGUMENT error with the message. */
    private StatusRuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    /** An INTERNAL error for a database failure. */
    private StatusRuntimeException internalError(SQLException e) {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Database error").asRuntimeException();
    }
}