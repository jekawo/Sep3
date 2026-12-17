using Tagalong.Grpc;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to the budget figures in the data server.</summary>
public interface IBudgetGateway
{
    /// <summary>The user's budget, planned activity costs and expense shares for a trip.</summary>
    public Task<PersonalBudgetSummary> GetPersonalBudgetSummary(long userId, long tripId);
}
