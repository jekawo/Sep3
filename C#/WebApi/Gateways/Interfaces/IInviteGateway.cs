using WebApi.Models.Trips;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to invites in the data server.</summary>
public interface IInviteGateway
{
    /// <summary>Stores a new invite link.</summary>
    Task<InviteLink> CreateLink(long userId, InviteLinkCreation link);

    /// <param name="tokenHash">Links are stored by the hash of their token.</param>
    Task<InviteLink> GetLink(string tokenHash);

    /// <summary>Adds the user to the trip the token belongs to, with their copy of the trip key.</summary>
    Task<Trip> AcceptLink(long userId, string tokenHash, string wrappedTripKey);

    /// <summary>Stores direct invites for several recipients.</summary>
    Task<IReadOnlyList<DirectInvite>> CreateDirect(long userId, DirectInviteCreation invites);

    /// <summary>Unanswered direct invites addressed to the user.</summary>
    Task<IReadOnlyList<PendingInvite>> GetPending(long userId);

    /// <summary>Accepts a direct invite and returns the trip joined.</summary>
    Task<Trip> AcceptDirect(long userId, long inviteId);
    /// <summary>Declines a direct invite.</summary>
    Task DeclineDirect(long userId, long inviteId);
}
