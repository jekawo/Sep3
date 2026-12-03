package tagalong.server;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.ExpenseDAO;
import tagalong.grpc.CreateExpenseRequest;
import tagalong.grpc.Expense;
import tagalong.grpc.ExpenseServiceGrpc;
import tagalong.grpc.ListExpensesRequest;
import tagalong.grpc.ListExpensesResponse;
import tagalong.grpc.ParticipantShare;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.sql.SQLException;
import java.time.DateTimeException;
import java.util.LinkedHashMap;
import java.util.Map;

// Data tier: the WebApi validates the expense and works out the shares before it gets here.
// This service only checks trip membership (like every other service) and saves or loads.
public class ExpenseServiceImpl
    extends ExpenseServiceGrpc.ExpenseServiceImplBase
{
  private final ExpenseDAO expenseDAO;
  private final TripAccess tripAccess;

  public ExpenseServiceImpl(ExpenseDAO expenseDAO, TripAccess tripAccess)
  {
    this.expenseDAO = expenseDAO;
    this.tripAccess = tripAccess;
  }

  @Override public void listExpenses(ListExpensesRequest request,
      StreamObserver<ListExpensesResponse> responseObserver)
  {
    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      ListExpensesResponse.Builder response = ListExpensesResponse.newBuilder()
          .addAllExpenses(expenseDAO.findByTrip(request.getTripId()));

      responseObserver.onNext(response.build());
      responseObserver.onCompleted();
    }
    catch (StatusRuntimeException e)
    {
      responseObserver.onError(e);
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
  }

  @Override public void createExpense(CreateExpenseRequest request,
      StreamObserver<Expense> responseObserver)
  {
    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      // Money is exact in the database, so the doubles from the proto are rounded to øre.
      BigDecimal total = toKroner(request.getAmount());

      Map<Long, BigDecimal> shares = new LinkedHashMap<>();
      for (ParticipantShare share : request.getSharesList())
      {
        shares.put(share.getUserId(), toKroner(share.getShare()));
      }

      Expense expense = expenseDAO.create(request, total, shares);

      responseObserver.onNext(expense);
      responseObserver.onCompleted();
    }
    catch (StatusRuntimeException e)
    {
      responseObserver.onError(e);
    }
    catch (SQLException e)
    {
      responseObserver.onError(internalError(e));
    }
    // The WebApi should never send these, but a malformed request must not crash the call:
    // an unknown split type (IllegalArgumentException) or a date that is not yyyy-MM-dd.
    catch (IllegalArgumentException | DateTimeException e)
    {
      responseObserver.onError(Status.INVALID_ARGUMENT
          .withDescription("Ugyldig udgift: " + e.getMessage())
          .asRuntimeException());
    }
  }

  private BigDecimal toKroner(double amount)
  {
    return BigDecimal.valueOf(amount).setScale(2, RoundingMode.HALF_UP);
  }

  private StatusRuntimeException internalError(SQLException e)
  {
    e.printStackTrace();
    return Status.INTERNAL.withDescription("Databasefejl").asRuntimeException();
  }
}
