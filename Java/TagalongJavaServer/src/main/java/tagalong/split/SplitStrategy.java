package tagalong.split;

import tagalong.grpc.CreateExpenseRequest;

import java.math.BigDecimal;
import java.util.Map;

public interface SplitStrategy
{
  /**
   * Works out what each participant owes for an expense.
   * one entry for each participant in the request
   * every share has 2 decimals (kroner and øre)
   * the shares add up exactly to the expense's total.
   * The service saves their sum as the total, so any leftover øre from rounding is the strategy's job.
   */
  Map<Long, BigDecimal> calculateShares(CreateExpenseRequest request);
}
