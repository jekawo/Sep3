using WebApi.Models.User;

namespace WebApi.Services.Interfaces;

/// <param name="RecoveryCode">Set only when the keys were created just now.</param>
public record UnlockedKey(byte[] PrivateKey, string? RecoveryCode = null);

/// <summary>A user's own key pair.</summary>
public interface IAccountKeyService
{
    /// <summary>A new key pair for a new account, and the recovery code to show once.</summary>
    (UserKeys Keys, string RecoveryCode) Create(string password);

    /// <summary>Opens the private key at login, creating the keys for a user who has none.</summary>
    Task<UnlockedKey> Unlock(long userId, string password);

    /// <returns>Null for a user without keys.</returns>
    Task<byte[]?> OpenWithPassword(long userId, string password);

    /// <returns>Null if the code is wrong.</returns>
    Task<(UserKeys Keys, byte[] PrivateKey)?> OpenWithRecoveryCode(long userId, string recoveryCode);

    (string WrappedPrivateKey, string KeySalt) WrapWithPassword(UserKeys keys, byte[] privateKey, string password);

    (string WrappedPrivateKey, string RecoveryCode) NewRecoveryCopy(UserKeys keys, byte[] privateKey);

    Task<UserKeys> Get(long userId);
}
