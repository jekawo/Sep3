namespace Tagalong.Contracts.DTOs;

public class BudgetSummaryDto
{
    /// <summary>null when the user has no budget for the trip. 0 is a valid budget.</summary>
    public double? Budget { get; set; }
    public List<ActivityExpenseDto> Activities { get; set; } = new();
    public List<object> Expenses { get; set; } = new();

    public double SpentBudget => Activities.Sum(a => a.Price);
}
