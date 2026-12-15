namespace WebApi.Models.User;

/// <param name="TokenHash">Base64 encoded hash. The token itself is never stored.</param>
/// <param name="ExpiresAt">UTC.</param>
/// <param name="Used">True once the token has been exchanged for a new one.</param>
/// <param name="WrappedPrivateKey">The user's key, encrypted with a key made from the token itself.</param>
public record StoredRefreshToken(long UserId, string TokenHash, DateTime ExpiresAt, bool Used = false,
    string WrappedPrivateKey = "");
