package tagalong.server;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.BudgetDAO;
import tagalong.grpc.BudgetServiceGrpc.*;
import tagalong.grpc.PersonalBudgetSummary;
import tagalong.grpc.PersonalBudgetSummaryRequest;

import java.sql.SQLException;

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
            responseObserver.onError(invalid("en rejse skal bruges for at kunne finde data"));
            return;
        }
        if (userId <= 0) {
            responseObserver.onError(invalid("en bruger skal bruges for at kunne finde data"));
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

    private StatusRuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    private StatusRuntimeException internalError(SQLException e) {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Databasefejl").asRuntimeException();
    }
}