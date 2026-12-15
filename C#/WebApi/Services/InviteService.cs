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
    INotificationService notifications,
    ITripKeyService tripKeys) : IInviteService
{
    private const int DefaultValidDays = 7;

    public async Task<InviteLinkResponse> CreateLink(long userId, CreateInviteLinkRequest request)
    {
        var token = InviteTokenGenerator.Generate();

        // Stored like a refresh token: only its hash, so the database alone cannot open the trip key.
        var link = await invites.CreateLink(userId, new InviteLinkCreation(
            request.TripId,
            RefreshTokenGenerator.Hash(token),
            request.ValidDays ?? DefaultValidDays,
            await tripKeys.WrapForLink(userId, request.TripId, token)));

        return link.ToResponse() with { Token = token };
    }

    public async Task<TripResponse> AcceptLink(long userId, string token)
    {
        var hash = RefreshTokenGenerator.Hash(token);
        var link = await invites.GetLink(hash);

        // The new member gets their copy of the trip key together with the membership.
        var tripKey = await tripKeys.WrapForNewMember(userId, link.TripId, token, link.WrappedTripKey);

        return (await invites.AcceptLink(userId, hash, tripKey)).ToResponse();
    }

    public async Task<IReadOnlyList<DirectInviteResponse>> CreateDirect(long userId,
        CreateDirectInviteRequest request)
    {
        // Saved before the invites, so an invited user never joins without the trip key.
        // Unknown recipients are left to the data server, which refuses the whole request.
        var recipientIds = new HashSet<long>();

        foreach (var recipient in request.Recipients)
        {
            if (await users.GetByLogin(recipient.Trim()) is { } found)
            {
                recipientIds.Add(found.Id);
            }
        }

        await tripKeys.ShareWith(userId, request.TripId, recipientIds);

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
