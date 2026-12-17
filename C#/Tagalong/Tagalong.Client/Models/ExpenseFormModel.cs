using System.ComponentModel.DataAnnotations;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Models;

/// <summary>The fields of the expense form.</summary>
public class ExpenseFormModel
{
    [Required(ErrorMessage = "Enter a description.")]
    public string Title { get; set; } = string.Empty;

    // Nullable, so an empty field shows "Enter an amount." instead of silently being 0.
    [Required(ErrorMessage = "Enter an amount.")]
    [Range(0.01, 100_000_000, ErrorMessage = "The amount must be greater than 0.")]
    public decimal? Amount { get; set; }

    // The switch always has one option selected, so this is not nullable.
    public SplitType SplitType { get; set; } = SplitType.Total;

    // Pre-filled with today, so the user only changes it for older expenses.
    [Required(ErrorMessage = "Choose a date.")]
    public DateOnly? Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Choose who paid.")]
    public int? PaidBy { get; set; }

    // The people ticked in "Split between". Only yourself means a personal payment.
    [MinLength(1, ErrorMessage = "Choose at least one person to split between.")]
    public List<int> ParticipantIds { get; set; } = new();

    /// <summary>Only call this after the form is valid: Amount, Date and PaidBy are then set.</summary>
    public CreateExpenseRequest ToRequest() => new()
    {
        Title = Title.Trim(),
        Amount = Amount!.Value,
        SplitType = SplitType,
        Date = Date,
        PaidBy = PaidBy!.Value,
        ParticipantIds = ParticipantIds.Select(id => (long)id).ToList()
    };
    
    /// <summary>The request that saves the form as changes to an expense.</summary>
    public UpdateExpenseRequest ToUpdateRequest() => new()
    {
        Title = Title.Trim(),
        Amount = Amount!.Value,
        SplitType = SplitType,
        Date = Date,
        PaidBy = PaidBy!.Value,
        ParticipantIds = ParticipantIds.Select(id => (long)id).ToList()
    };
}
