using Tagalong.Grpc;

namespace WebApi.Gateways.Interfaces;

public interface IBudgetGateway
{
    public Task<PersonalBudgetSummary> GetPersonalBudgetSummary(long userId, long tripId);
}
