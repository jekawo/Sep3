using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

public interface IInviteGateway
{
    Task<InviteLink> CreateLink(long userId, InviteLinkCreation link);

    /// <summary>Adds the user to the trip the token belongs to.</summary>
    Task<Trip> AcceptLink(long userId, string token);

    Task<IReadOnlyList<DirectInvite>> CreateDirect(long userId, DirectInviteCreation invites);

    /// <summary>Unanswered direct invites addressed to the user.</summary>
    Task<IReadOnlyList<PendingInvite>> GetPending(long userId);

    Task<Trip> AcceptDirect(long userId, long inviteId);
    Task DeclineDirect(long userId, long inviteId);
}
