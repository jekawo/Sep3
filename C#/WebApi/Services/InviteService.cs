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

    public async Task<TripResponse> AcceptLink(long userId, string token)
    {
        var trip = (await invites.AcceptLink(userId, token)).ToResponse();

        await NotifyJoined(userId, trip.Id);

        return trip;
    }

    public async Task<IReadOnlyList<DirectInviteResponse>> CreateDirect(long userId,
        CreateDirectInviteRequest request)
    {
        var created = await invites.CreateDirect(userId, new DirectInviteCreation(
            request.TripId,
            request.Recipients,
            request.ValidDays ?? DefaultValidDays));

        // The invited users see the invite without refreshing. They exist, or the data server refused.
        // One person invited by both email and username still gets one notification.
        var alreadyNotified = new HashSet<long>();

        foreach (var invite in created.DistinctBy(invite => invite.Recipient))
        {
            if (await users.GetByLogin(invite.Recipient) is { } invited && alreadyNotified.Add(invited.Id))
            {
                await notifier.UserChanged(invited.Id, UserScope.Invites);

                // The sender, trip and the invite to answer are stored, so the client can show
                // "Hatice invited you to Copenhagen weekend" with Accept and Decline.
                await notifications.Notify([invited.Id], NotificationType.InviteReceived,
                    "You have been invited to a trip", tripId: invite.TripId,
                    actorId: userId, referenceId: invite.Id);
            }
        }

        return created.Select(invite => invite.ToResponse()).ToList();
    }

    public async Task<IReadOnlyList<PendingInviteResponse>> GetPending(long userId)
    {
        var pending = await invites.GetPending(userId);

        return pending.Select(invite => invite.ToResponse()).ToList();
    }

    public async Task<TripResponse> AcceptDirect(long userId, long inviteId)
    {
        var trip = (await invites.AcceptDirect(userId, inviteId)).ToResponse();

        await notifications.MarkInviteHandled(userId, inviteId, trip.Id);
        await NotifyJoined(userId, trip.Id);

        return trip;
    }

    // The "You joined ..." entry in the user's own list. It is already read, and joining the same trip
    // again replaces it, because the trip is its reference.
    private Task NotifyJoined(long userId, long tripId) =>
        notifications.Notify([userId], NotificationType.TripJoined, "You joined a trip",
            tripId: tripId, actorId: userId, referenceId: tripId, alreadyRead: true);

    public async Task DeclineDirect(long userId, long inviteId)
    {
        await invites.DeclineDirect(userId, inviteId);

        await notifications.MarkInviteHandled(userId, inviteId);
    }
}
