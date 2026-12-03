package tagalong.split;

import tagalong.grpc.CreateExpenseRequest;

import java.math.BigDecimal;
import java.util.LinkedHashMap;
import java.util.Map;

public class TotalSplit implements SplitStrategy
{
  @Override public Map<Long, BigDecimal> calculateShares(
      CreateExpenseRequest request)
  {
    long ore = Math.round(request.getAmount() * 100);
    int participantCount = request.getParticipantsCount();
    // Already validated that there are not 0 participants
    long base = ore / participantCount;
    long remainder = ore % participantCount;

    Map<Long, BigDecimal> shares = new LinkedHashMap<>();

    for (int i = 0; i < participantCount; i++)
    {
      long sharePerPerson;
      if (i < remainder)
      {
        sharePerPerson = base + 1;
      }
      else
      {
        sharePerPerson = base;
      }
      shares.put(request.getParticipants(i),
          BigDecimal.valueOf(sharePerPerson, 2));
    }
    return shares;
  }
}
