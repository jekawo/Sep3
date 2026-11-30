using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace WebApi.Services.Interfaces;

public interface IInviteService
{
    /// <summary>Creates an invite link for a trip the user is a member of.</summary>
    Task<InviteLinkResponse> CreateLink(long userId, CreateInviteLinkRequest request);

    Task<TripResponse> AcceptLink(long userId, string token);

    /// <summary>Invites specific users to a trip the user is a member of.</summary>
    Task<IReadOnlyList<DirectInviteResponse>> CreateDirect(long userId, CreateDirectInviteRequest request);

    /// <summary>Unanswered direct invites addressed to the user's email or username.</summary>
    Task<IReadOnlyList<PendingInviteResponse>> GetPending(long userId);

    Task<TripResponse> AcceptDirect(long userId, long inviteId);
    Task DeclineDirect(long userId, long inviteId);
}
