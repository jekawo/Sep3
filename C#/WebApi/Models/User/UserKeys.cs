namespace WebApi.Models.User;

/// <summary>A user's key pair as it is stored. All values are Base64, and empty for a user without keys.</summary>
/// <param name="WrappedPrivateKey">Encrypted with a key made from the password and <paramref name="KeySalt"/>.</param>
/// <param name="RecoveryWrappedPrivateKey">Encrypted with a key made from the recovery code.</param>
public record UserKeys(string PublicKey, string WrappedPrivateKey, string KeySalt, string RecoveryWrappedPrivateKey)
{
    public static readonly UserKeys None = new("", "", "", "");

    public bool Exist => PublicKey.Length > 0;
}
