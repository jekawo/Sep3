using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Invite links and direct invites, stored by the data server.</summary>
public class GrpcInviteGateway(Proto.InviteService.InviteServiceClient client) : IInviteGateway
{
    /// <inheritdoc />
    public async Task<InviteLink> CreateLink(long userId, InviteLinkCreation link)
    {
        var response = await client.CreateInviteLinkAsync(new Proto.CreateInviteLinkRequest
        {
            RequestingUserId = userId,
            TripId = link.TripId,
            Token = link.Token,
            ValidDays = link.ValidDays,
            WrappedTripKey = link.WrappedTripKey
        });

        return response.ToModel();
    }

    /// <inheritdoc />
    public async Task<InviteLink> GetLink(string tokenHash) =>
        (await client.GetInviteLinkAsync(new Proto.GetInviteLinkRequest { Token = tokenHash })).ToModel();

    /// <inheritdoc />
    public async Task<Trip> AcceptLink(long userId, string tokenHash, string wrappedTripKey) =>
        (await client.AcceptInviteLinkAsync(new Proto.AcceptInviteLinkRequest
        {
            UserId = userId,
            Token = tokenHash,
            WrappedTripKey = wrappedTripKey
        }))
        .ToModel();

    /// <inheritdoc />
    public async Task<IReadOnlyList<DirectInvite>> CreateDirect(long userId, DirectInviteCreation invites)
    {
        var request = new Proto.CreateDirectInvitesRequest
        {
            RequestingUserId = userId,
            TripId = invites.TripId,
            ValidDays = invites.ValidDays
        };
        // Repeated fields are read-only properties, so items are added to the existing list.
        request.Recipients.AddRange(invites.Recipients);

        var response = await client.CreateDirectInvitesAsync(request);

        return response.Invites.Select(invite => invite.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PendingInvite>> GetPending(long userId)
    {
        var response = await client.ListPendingInvitesAsync(
            new Proto.ListPendingInvitesRequest { UserId = userId });

        return response.Invites.Select(invite => invite.ToModel()).ToList();
    }

    /// <inheritdoc />
    public async Task<Trip> AcceptDirect(long userId, long inviteId) =>
        (await client.AcceptDirectInviteAsync(Answer(userId, inviteId))).ToModel();

    /// <inheritdoc />
    public async Task DeclineDirect(long userId, long inviteId) =>
        await client.DeclineDirectInviteAsync(Answer(userId, inviteId));

    private static Proto.AnswerDirectInviteRequest Answer(long userId, long inviteId) =>
        new() { UserId = userId, InviteId = inviteId };
}
