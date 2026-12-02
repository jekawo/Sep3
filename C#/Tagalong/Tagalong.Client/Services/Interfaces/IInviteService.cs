using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services.Interfaces;

public interface IInviteService
{
    Task<List<PendingInviteResponse>> GetPendingInvitesAsync();

    Task DeclineAsync(long inviteId);

    Task<List<DirectInviteResponse>> CreateDirectInviteAsync(
        CreateDirectInviteRequest request);

    Task<InviteLinkResponse> CreateInviteLinkAsync(
        CreateInviteLinkRequest request);

    Task<TripResponse> AcceptDirectInviteAsync(long inviteId);

    Task<TripResponse> AcceptInviteLinkAsync(
        AcceptInviteLinkRequest request);
}