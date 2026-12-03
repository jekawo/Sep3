package tagalong.split;

import tagalong.grpc.CreateExpenseRequest;

import java.math.BigDecimal;
import java.util.LinkedHashMap;
import java.util.Map;

public class PerPersonSplit implements SplitStrategy
{
  @Override public Map<Long, BigDecimal> calculateShares(
      CreateExpenseRequest request)
  {
    long ore = Math.round(request.getAmount() * 100);
    BigDecimal sharePerPerson = BigDecimal.valueOf(ore, 2);

    Map<Long, BigDecimal> shares = new LinkedHashMap<>();
    for (long participantId : request.getParticipantsList())
    {
      shares.put(participantId, sharePerPerson);
    }
    return shares;
  }
}
