namespace Tagalong.Contracts.DTOs;

/// <summary>One member's budget for a trip and what counts against it.</summary>
public class BudgetSummaryDto
{
    /// <summary>null when the user has no budget for the trip. 0 is a valid budget.</summary>
    public double? Budget { get; set; }

    /// <summary>The activities the user upvoted, with their price per person.</summary>
    public List<ActivityExpenseDto> Activities { get; set; } = new();

    /// <summary>The user's share of the trip's expenses so far, whoever paid them.</summary>
    public double Spent { get; set; }

    /// <summary>What the activities the user voted for will cost them.</summary>
    public double Planned => Activities.Sum(a => a.Price);
}
