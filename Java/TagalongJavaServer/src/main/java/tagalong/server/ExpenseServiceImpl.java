package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.ExpenseDAO;
import tagalong.grpc.*;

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
      responseObserver.onError(Status.INVALID_ARGUMENT.withDescription(
          "Invalid expense: " + e.getMessage()).asRuntimeException());
    }
  }

  @Override public void getExpense(GetExpenseRequest request,
      StreamObserver<Expense> responseObserver)
  {
    try
    {
      Expense expense = expenseDAO.findById(request.getExpenseId())
          .orElseThrow(() -> Status.NOT_FOUND
              .withDescription("The expense does not exist")
              .asRuntimeException());

      tripAccess.checkMember(expense.getTripId(),
          request.getRequestingUserId());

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
  }

  @Override public void updateExpense(UpdateExpenseRequest request,
      StreamObserver<Expense> responseObserver)
  {
    try
    {
      Expense expense = expenseDAO.findById(request.getExpenseId()).orElseThrow(
          () -> Status.NOT_FOUND.withDescription("The expense does not exist")
              .asRuntimeException());

      checkCanEdit(expense, request.getRequestingUserId());
      BigDecimal total = toKroner(request.getAmount());
      Map<Long, BigDecimal> shares = new LinkedHashMap<>();
      for (ParticipantShare share : request.getSharesList())
      {
        shares.put(share.getUserId(), toKroner(share.getShare()));
      }

      Expense updatedExpense = expenseDAO.update(request, total, shares);

      responseObserver.onNext(updatedExpense);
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
    catch (IllegalArgumentException | DateTimeException e)
    {
      responseObserver.onError(Status.INVALID_ARGUMENT.withDescription(
          "invalid expense: " + e.getMessage()).asRuntimeException());
    }
  }

  @Override public void deleteExpense(DeleteExpenseRequest request,
      StreamObserver<Empty> responseObserver)
  {
    try
    {
      Expense expense = expenseDAO.findById(request.getExpenseId()).orElseThrow(
          () -> Status.NOT_FOUND.withDescription("The expense does not exist")
              .asRuntimeException());

      checkCanEdit(expense, request.getRequestingUserId());

      if (!expenseDAO.delete(request.getExpenseId()))
      {
        throw Status.NOT_FOUND.withDescription("The expense does not exist")
            .asRuntimeException();
      }

      responseObserver.onNext(Empty.getDefaultInstance());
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

  /** Rejects the request unless the user may change the expense. */
  private void checkCanEdit(Expense expense, long userId)
      throws SQLException
  {
    tripAccess.checkMember(expense.getTripId(), userId);

    boolean createdByShares = expense.getParticipantsList().stream()
        .anyMatch(participant -> participant.getUserId() == expense.getCreatedBy());

    if (!EditRules.canEditExpense(userId, expense.getCreatedBy(), expense.getCreatedByDeleted(),
        createdByShares, expense.getPaidBy(), expense.getPaidByDeleted()))
    {
      throw Status.PERMISSION_DENIED
          .withDescription("You do not have access to edit the expense")
          .asRuntimeException();
    }
  }

  /** Converts an amount to a decimal with two places. */
  private BigDecimal toKroner(double amount)
  {
    return BigDecimal.valueOf(amount).setScale(2, RoundingMode.HALF_UP);
  }

  /** An INTERNAL error for a database failure. */
  private StatusRuntimeException internalError(SQLException e)
  {
    e.printStackTrace();
    return Status.INTERNAL.withDescription("Database error").asRuntimeException();
  }

}
