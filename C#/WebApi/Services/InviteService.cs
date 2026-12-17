using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.Trips;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Invite links and direct invites. Every way into a trip also hands over the trip key.</summary>
public class InviteService(
    IInviteGateway invites,
    IUserGateway users,
    ITripNotifier notifier,
    INotificationService notifications,
    ITripKeyService tripKeys) : IInviteService
{
    private const int DefaultValidDays = 7;

    /// <inheritdoc />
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

    /// <inheritdoc />
    public async Task<TripResponse> AcceptLink(long userId, string token)
    {
        var hash = RefreshTokenGenerator.Hash(token);
        var link = await invites.GetLink(hash);

        // The new member gets their copy of the trip key together with the membership.
        var tripKey = await tripKeys.WrapForNewMember(userId, link.TripId, token, link.WrappedTripKey);

        var trip = (await invites.AcceptLink(userId, hash, tripKey)).ToResponse();

        await NotifyJoined(userId, trip.Id);

        return trip;
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public async Task<IReadOnlyList<PendingInviteResponse>> GetPending(long userId)
    {
        var pending = await invites.GetPending(userId);

        return pending.Select(invite => invite.ToResponse()).ToList();
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public async Task DeclineDirect(long userId, long inviteId)
    {
        await invites.DeclineDirect(userId, inviteId);

        await notifications.MarkInviteHandled(userId, inviteId);
    }
}
