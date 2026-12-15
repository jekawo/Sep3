namespace WebApi.Models.User;

/// <summary>The fields to change on a user. Null means unchanged.</summary>
/// <param name="PasswordHash">Base64 encoded. Set together with <paramref name="Salt"/>.</param>
/// <param name="Salt">Base64 encoded.</param>
public record UserUpdate(long Id, string? Username, string? Email, string? Name, string? PasswordHash, string? Salt,
    string? WrappedPrivateKey = null, string? KeySalt = null, string? RecoveryWrappedPrivateKey = null)
{
    public bool HasChanges => Username is not null || Email is not null || Name is not null || PasswordHash is not null
        || WrappedPrivateKey is not null || RecoveryWrappedPrivateKey is not null;
}
