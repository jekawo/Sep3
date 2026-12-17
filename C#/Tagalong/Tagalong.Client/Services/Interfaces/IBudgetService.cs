using Tagalong.Contracts.DTOs;
namespace Tagalong.Client.Services.Interfaces;

/// <summary>The budget of a trip.</summary>
public interface IBudgetService
{
    /// <summary>The logged-in user's own budget summary for the trip.</summary>
    Task<BudgetSummaryDto> GetBudgetSummaryAsync(int tripId);

    /// <summary>Sets the logged-in user's own budget for the trip. null removes it.</summary>
    Task SetBudgetAsync(int tripId, decimal? budget);
}
