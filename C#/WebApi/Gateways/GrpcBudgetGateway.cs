using WebApi.Gateways.Interfaces;

using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Budget figures from the data server.</summary>
public class GrpcBudgetGateway(Proto.BudgetService.BudgetServiceClient client) : IBudgetGateway
{
    /// <inheritdoc />
    public async Task<Proto.PersonalBudgetSummary> GetPersonalBudgetSummary(long userId, long tripId)
    {
        var request = new Proto.PersonalBudgetSummaryRequest()
        {
            User = userId,
            TripId = tripId
        };

        var serviceResult = await client.GetPersonalBudgetSummaryAsync(request);

        return serviceResult;
    }
}
