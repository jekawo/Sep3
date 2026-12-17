using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>Inviting people and answering invites.</summary>
public interface IInviteService
{
    /// <summary>The invites waiting for the user.</summary>
    Task<List<PendingInviteResponse>> GetPendingInvitesAsync();

    /// <summary>Declines a direct invite.</summary>
    Task DeclineAsync(long inviteId);

    Task<List<DirectInviteResponse>> CreateDirectInviteAsync(
        CreateDirectInviteRequest request);

    Task<InviteLinkResponse> CreateInviteLinkAsync(
        CreateInviteLinkRequest request);

    /// <summary>Accepts a direct invite.</summary>
    Task<TripResponse> AcceptDirectInviteAsync(long inviteId);

    Task<TripResponse> AcceptInviteLinkAsync(
        AcceptInviteLinkRequest request);
}