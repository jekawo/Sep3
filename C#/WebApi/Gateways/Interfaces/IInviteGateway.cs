using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

public interface IInviteGateway
{
    Task<InviteLink> CreateLink(long userId, InviteLinkCreation link);

    /// <param name="tokenHash">Links are stored by the hash of their token.</param>
    Task<InviteLink> GetLink(string tokenHash);

    /// <summary>Adds the user to the trip the token belongs to, with their copy of the trip key.</summary>
    Task<Trip> AcceptLink(long userId, string tokenHash, string wrappedTripKey);

    Task<IReadOnlyList<DirectInvite>> CreateDirect(long userId, DirectInviteCreation invites);

    /// <summary>Unanswered direct invites addressed to the user.</summary>
    Task<IReadOnlyList<PendingInvite>> GetPending(long userId);

    Task<Trip> AcceptDirect(long userId, long inviteId);
    Task DeclineDirect(long userId, long inviteId);
}
