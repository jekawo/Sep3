namespace Tagalong.Contracts.DTOs;

/// <summary>The planned cost of one activity in the budget summary.</summary>
public class ActivityExpenseDto
{
    public string Title { get; set; } = string.Empty;
    public double Price { get; set; }
}
