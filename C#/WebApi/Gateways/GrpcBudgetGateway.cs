using WebApi.Gateways.Interfaces;

using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcBudgetGateway(Proto.BudgetService.BudgetServiceClient client) : IBudgetGateway
{
    public async Task<Proto.BudgetSummary> GetBudgetSummary(long userId, long tripId)
    {
        var request = new Proto.BudgetSummaryRequest()
        {
            User = userId,
            TripId = tripId
        };

        var serviceResult = await client.GetBudgetSummaryAsync(request);

        return serviceResult;
    }
}
