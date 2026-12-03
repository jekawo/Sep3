package tagalong.server;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.ExpenseDAO;
import tagalong.dao.TripDAO;
import tagalong.grpc.*;
import tagalong.split.PerPersonSplit;
import tagalong.split.SplitStrategy;
import tagalong.split.TotalSplit;

import java.math.BigDecimal;
import java.sql.SQLException;
import java.time.LocalDate;
import java.time.format.DateTimeParseException;
import java.util.EnumMap;
import java.util.HashSet;
import java.util.Map;

public class ExpenseServiceImpl
    extends ExpenseServiceGrpc.ExpenseServiceImplBase
{
  private final ExpenseDAO expenseDAO;
  private final TripAccess tripAccess;
  private final TripDAO tripDAO;

  private final Map<SplitType, SplitStrategy> splitStrategies;

  public ExpenseServiceImpl(ExpenseDAO expenseDAO, TripDAO tripDAO,
      TripAccess tripAccess)
  {
    this.expenseDAO = expenseDAO;
    this.tripDAO = tripDAO;
    this.tripAccess = tripAccess;

    this.splitStrategies = new EnumMap<>(SplitType.class);

    splitStrategies.put(SplitType.SPLIT_TYPE_TOTAL, new TotalSplit());
    splitStrategies.put(SplitType.SPLIT_TYPE_PER_PERSON, new PerPersonSplit());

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
    if (request.getTitle().isBlank())
    {
      responseObserver.onError(invalid("Description cannot be empty"));
      return;
    }
    if (request.getAmount() <= 0)
    {
      responseObserver.onError(invalid("The total has to be positive"));
      return;
    }
    if (request.getSplitType() == SplitType.SPLIT_TYPE_UNSPECIFIED
        || request.getSplitType() == SplitType.UNRECOGNIZED)
    {
      responseObserver.onError(invalid("Split type unsupported"));
      return;
    }
    if (request.getParticipantsList().isEmpty())
    {
      responseObserver.onError(invalid("Choose at least one participant"));
      return;
    }
    if (request.getParticipantsList().size() != new HashSet<>(
        request.getParticipantsList()).size())
    {
      responseObserver.onError(
          invalid("A participant can only be chosen once"));
      return;
    }
    if (request.getDate().isBlank())
    {
      responseObserver.onError(invalid("Date must be chosen"));
      return;
    }

    try
    {
      LocalDate.parse(request.getDate());
    }
    catch (DateTimeParseException e)
    {
      responseObserver.onError(invalid("Date must be yyyy-MM-dd"));
      return;
    }

    try
    {
      tripAccess.checkMember(request.getTripId(),
          request.getRequestingUserId());

      if (!tripDAO.isMember(request.getTripId(), request.getPaidBy()))
      {
        responseObserver.onError(invalid("The payer is not part of the trip"));
        return;
      }

      for (long participantId : request.getParticipantsList())
      {
        if (!tripDAO.isMember(request.getTripId(), participantId))
        {
          responseObserver.onError(invalid(
              "The total can only be split between people on the trip"));
          return;
        }
      }

      SplitStrategy strategy = splitStrategies.get(request.getSplitType());
      if (strategy == null)
      {
        responseObserver.onError(
            invalid("The split type is not yet supported"));
        return;
      }
      Map<Long, BigDecimal> shares = strategy.calculateShares(request);

      BigDecimal total = BigDecimal.ZERO;

      for (BigDecimal share : shares.values())
      {
        total = total.add(share);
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
  }

  private StatusRuntimeException invalid(String message)
  {
    return Status.INVALID_ARGUMENT.withDescription(message)
        .asRuntimeException();
  }

  private StatusRuntimeException internalError(SQLException e)
  {
    e.printStackTrace();
    return Status.INTERNAL.withDescription("Databasefejl").asRuntimeException();
  }

}
