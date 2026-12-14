using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

public class InviteService(
    IInviteGateway invites,
    IUserGateway users,
    ITripNotifier notifier,
    INotificationService notifications) : IInviteService
{
    private const int DefaultValidDays = 7;

    public async Task<InviteLinkResponse> CreateLink(long userId, CreateInviteLinkRequest request)
    {
        var link = await invites.CreateLink(userId, new InviteLinkCreation(
            request.TripId,
            InviteTokenGenerator.Generate(),
            request.ValidDays ?? DefaultValidDays));

        return link.ToResponse();
    }

    public async Task<TripResponse> AcceptLink(long userId, string token) =>
        (await invites.AcceptLink(userId, token)).ToResponse();

    public async Task<IReadOnlyList<DirectInviteResponse>> CreateDirect(long userId,
        CreateDirectInviteRequest request)
    {
        var created = await invites.CreateDirect(userId, new DirectInviteCreation(
            request.TripId,
            request.Recipients,
            request.ValidDays ?? DefaultValidDays));

        // The invited users see the invite without refreshing. They exist, or the data server refused.
        foreach (var invite in created.DistinctBy(invite => invite.Recipient))
        {
            if (await users.GetByLogin(invite.Recipient) is { } invited)
            {
                await notifier.UserChanged(invited.Id, UserScope.Invites);

                await notifications.Notify([invited.Id], NotificationType.InviteReceived,
                    "You have been invited to a trip", tripId: invite.TripId);
            }
        }

        return created.Select(invite => invite.ToResponse()).ToList();
    }

    public async Task<IReadOnlyList<PendingInviteResponse>> GetPending(long userId)
    {
        var pending = await invites.GetPending(userId);

        return pending.Select(invite => invite.ToResponse()).ToList();
    }

    public async Task<TripResponse> AcceptDirect(long userId, long inviteId) =>
        (await invites.AcceptDirect(userId, inviteId)).ToResponse();

    public Task DeclineDirect(long userId, long inviteId) => invites.DeclineDirect(userId, inviteId);
}
