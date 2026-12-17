using System.Text.Json.Serialization;

namespace Tagalong.Contracts.Request;

/// <summary>How the amount of an expense is shared.</summary>
// Sent as "Total" / "PerPerson" in JSON instead of 0 / 1, which is easier to read and test.
[JsonConverter(typeof(JsonStringEnumConverter<SplitType>))]
public enum SplitType
{
    /// <summary>The amount is the total and is shared equally between the chosen people.</summary>
    Total,

    /// <summary>Every chosen person pays the amount.</summary>
    PerPerson
}

/// <summary>The trip is given by the route. The server works out each person's share.</summary>
public class CreateExpenseRequest
{
    public string Title { get; set; } = string.Empty;

    /// <summary>What the user typed: the total, or the amount per person (see <see cref="SplitType"/>).</summary>
    public decimal Amount { get; set; }

    // Nullable, so a request without a split type is reported instead of silently becoming Total.
    public SplitType? SplitType { get; set; }

    public DateOnly? Date { get; set; }

    /// <summary>The user who paid. Can be someone other than the caller.</summary>
    public long PaidBy { get; set; }

    /// <summary>The people the expense is split between. Only the caller means a personal payment.</summary>
    public List<long> ParticipantIds { get; set; } = [];
}

/// <summary>The new values of an expense.</summary>
public class UpdateExpenseRequest : CreateExpenseRequest
{
}