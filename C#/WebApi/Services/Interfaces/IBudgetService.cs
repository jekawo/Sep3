using Tagalong.Contracts.DTOs;

namespace WebApi.Services.Interfaces;

public interface IBudgetService
{
    public Task<BudgetSummaryDto> GetBudgetSummaryAsync(long tripId, long userId);
}
