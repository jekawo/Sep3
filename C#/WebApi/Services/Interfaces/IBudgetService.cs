using Tagalong.Contracts.DTOs;

namespace WebApi.Services.Interfaces;

/// <summary>The budget overview of a trip.</summary>
public interface IBudgetService
{
    /// <summary>The caller's personal budget, planned activity costs and expense shares for a trip.</summary>
    public Task<BudgetSummaryDto> GetBudgetSummaryAsync(long tripId, long userId);
}
