using Tagalong.Grpc;

namespace WebApi.Gateways.Interfaces;

public interface IBudgetGateway
{
    public Task<BudgetSummary> GetBudgetSummary(long userId, long tripId);
}
