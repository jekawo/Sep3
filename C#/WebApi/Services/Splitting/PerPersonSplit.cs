using Tagalong.Contracts.Request;

namespace WebApi.Services.Splitting;

/// <summary>Every chosen person pays the amount, so the total is the amount times the number of people.</summary>
public class PerPersonSplit : ISplitStrategy
{
    /// <inheritdoc />
    public IReadOnlyDictionary<long, decimal> CalculateShares(CreateExpenseRequest request)
    {
        // Rounded to whole øre, so a share never has more than 2 decimals.
        var share = Ore.ToKroner(Ore.FromKroner(request.Amount));

        return request.ParticipantIds.ToDictionary(participantId => participantId, _ => share);
    }
}
