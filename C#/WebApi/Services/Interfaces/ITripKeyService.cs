namespace WebApi.Services.Interfaces;

/// <summary>
/// The key shared by a trip's members. Everyone gets a copy before or while they join,
/// so nobody has to wait for another member to open files.
/// </summary>
public interface ITripKeyService
{
    /// <summary>The trip key, read with the current user's key. Created if the trip has none.</summary>
    Task<byte[]> GetKey(long userId, long tripId);

    /// <summary>Saves copies for people about to be invited.</summary>
    Task ShareWith(long userId, long tripId, IReadOnlyCollection<long> recipientIds);

    /// <summary>The copy stored with an invite link, openable only with the link's token.</summary>
    Task<string> WrapForLink(long userId, long tripId, string token);

    /// <summary>Turns the copy stored with an invite link into the new member's own copy.</summary>
    Task<string> WrapForNewMember(long userId, long tripId, string token, string wrappedForLink);
}
