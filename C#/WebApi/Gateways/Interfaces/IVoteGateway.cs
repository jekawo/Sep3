namespace WebApi.Gateways.Interfaces;

/// <summary>The data server checks that the user is a member of the activity's trip.</summary>
public interface IVoteGateway
{
    /// <summary>Upvoting twice still counts as one vote.</summary>
    Task Upvote(long userId, long activityId);

    /// <summary>Removes the user's vote from an activity.</summary>
    Task Remove(long userId, long activityId);
}
