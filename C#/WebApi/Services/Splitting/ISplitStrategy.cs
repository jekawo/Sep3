using Tagalong.Contracts.Request;

namespace WebApi.Services.Splitting;

/// <summary>
/// Works out what each person owes for an expense. There is one strategy per <see cref="SplitType"/>
/// (the Strategy pattern), so a new way to split, such as percentages or custom amounts,
/// is a new class instead of a longer if/else.
/// </summary>
public interface ISplitStrategy
{
    /// <summary>
    /// Returns one entry per id in <see cref="CreateExpenseRequest.ParticipantIds"/>, each with at most
    /// 2 decimals. The shares add up to exactly the expense's total: the service saves their sum as
    /// the total, so any øre left over from rounding is the strategy's job.
    /// The whole request is passed so later strategies can read percentages or custom amounts from it.
    /// The request must already be validated (at least one participant, no duplicates).
    /// </summary>
    IReadOnlyDictionary<long, decimal> CalculateShares(CreateExpenseRequest request);
}

/// <summary>Converts between kroner and whole øre, so splitting never creates fractions of an øre.</summary>
internal static class Ore
{
    /// <summary>Converts an amount in kroner to whole øre.</summary>
    public static long FromKroner(decimal kroner) =>
        (long)Math.Round(kroner * 100, MidpointRounding.AwayFromZero);

    /// <summary>Converts whole øre back to kroner.</summary>
    public static decimal ToKroner(long ore) => ore / 100m;
}
