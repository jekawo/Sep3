namespace WebApi.Models.Trips;

/// <summary>One user's copy of a trip's key.</summary>
/// <param name="WrappedKey">Base64 encoded.</param>
/// <param name="ServerWrapped">True if the user had no key pair, so the server's key was used.</param>
public record TripKey(long TripId, long UserId, string WrappedKey, bool ServerWrapped = false);

/// <param name="PublicKey">Base64 encoded. Empty for a user without a key pair.</param>
public record TripKeyRecipient(long UserId, string PublicKey);
