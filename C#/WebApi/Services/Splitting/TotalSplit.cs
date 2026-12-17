using Tagalong.Contracts.Request;

namespace WebApi.Services.Splitting;

/// <summary>The amount is the total and is shared equally.</summary>
public class TotalSplit : ISplitStrategy
{
    /// <inheritdoc />
    public IReadOnlyDictionary<long, decimal> CalculateShares(CreateExpenseRequest request)
    {
        var participants = request.ParticipantIds;

        // Calculated in whole øre: 620 kr / 3 = 62000 øre / 3 = 20666 each with 2 øre left over.
        // The first two people get one øre more: 206.67 + 206.67 + 206.66 = 620.00.
        var ore = Ore.FromKroner(request.Amount);
        var baseShare = ore / participants.Count;
        var remainder = ore % participants.Count;

        var shares = new Dictionary<long, decimal>();
        for (var i = 0; i < participants.Count; i++)
        {
            var share = i < remainder ? baseShare + 1 : baseShare;
            shares[participants[i]] = Ore.ToKroner(share);
        }

        return shares;
    }
}
