using WebApi.Gateways.Interfaces;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

public class GrpcVoteGateway(Proto.VoteService.VoteServiceClient client) : IVoteGateway
{
    // The data server also supports downvotes, which the application does not use yet.
    public async Task Upvote(long userId, long activityId) =>
        await client.SetVoteAsync(new Proto.SetVoteRequest
        {
            UserId = userId, ActivityId = activityId, Value = Proto.VoteValue.Up
        });

    public async Task Remove(long userId, long activityId) =>
        await client.RemoveVoteAsync(new Proto.RemoveVoteRequest { UserId = userId, ActivityId = activityId });
}
