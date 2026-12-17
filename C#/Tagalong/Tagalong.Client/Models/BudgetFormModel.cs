using System.ComponentModel.DataAnnotations;

namespace Tagalong.Client.Models;

/// <summary>The fields of the personal budget form.</summary>
public class BudgetFormModel
{
    [Required(ErrorMessage = "Enter an amount.")]
    [Range(0, 100_000_000, ErrorMessage = "The budget cannot be negative.")]
    public decimal? Amount { get; set; }
}
