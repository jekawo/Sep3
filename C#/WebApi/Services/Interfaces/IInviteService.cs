using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

/// <summary>Inviting people to trips.</summary>
public interface IInviteService
{
    /// <summary>Creates an invite link and returns its token, which is not stored in readable form.</summary>
    /// <summary>Creates an invite link for a trip the user is a member of.</summary>
    Task<InviteLinkResponse> CreateLink(long userId, CreateInviteLinkRequest request);

    /// <summary>Joins the caller to the trip of an invite link.</summary>
    Task<TripResponse> AcceptLink(long userId, string token);
/// <summary>Invites people by username or email.</summary>

    /// <summary>Lists the invites waiting for the user.</summary>
    /// <summary>Invites specific users to a trip the user is a member of.</summary>
    Task<IReadOnlyList<DirectInviteResponse>> CreateDirect(long userId, CreateDirectInviteRequest request);

    /// <summary>Unanswered direct invites addressed to the user's email or username.</summary>
    Task<IReadOnlyList<PendingInviteResponse>> GetPending(long userId);

    /// <summary>Accepts a direct invite and returns the trip.</summary>
    Task<TripResponse> AcceptDirect(long userId, long inviteId);
    /// <summary>Declines a direct invite.</summary>
    Task DeclineDirect(long userId, long inviteId);
}
