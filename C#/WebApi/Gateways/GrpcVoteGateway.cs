using WebApi.Gateways.Interfaces;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Activity votes, stored by the data server.</summary>
public class GrpcVoteGateway(Proto.VoteService.VoteServiceClient client) : IVoteGateway
{
    // The data server also supports downvotes, which the application does not use yet.
    public async Task Upvote(long userId, long activityId) =>
        await client.SetVoteAsync(new Proto.SetVoteRequest
        {
            UserId = userId, ActivityId = activityId, Value = Proto.VoteValue.Up
        });

    /// <inheritdoc />
    public async Task Remove(long userId, long activityId) =>
        await client.RemoveVoteAsync(new Proto.RemoveVoteRequest { UserId = userId, ActivityId = activityId });
}
