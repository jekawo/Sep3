using System.Security.Cryptography;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using WebApi.Models.User;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Creates and opens users' key pairs, which protect their copies of the trip keys.</summary>
public class AccountKeyService(IKeyGateway keys, ServerKey serverKey) : IAccountKeyService
{
    /// <inheritdoc />
    public (UserKeys Keys, string RecoveryCode) Create(string password)
    {
        var pair = FileCrypto.NewKeyPair();
        var created = new UserKeys(Convert.ToBase64String(pair.PublicKey), "", "", "");

        var (wrapped, salt) = WrapWithPassword(created, pair.PrivateKey, password);
        var (recovery, code) = NewRecoveryCopy(created, pair.PrivateKey);

        return (created with { WrappedPrivateKey = wrapped, KeySalt = salt, RecoveryWrappedPrivateKey = recovery },
            code);
    }

    /// <inheritdoc />
    public async Task<UnlockedKey> Unlock(long userId, string password)
    {
        var stored = await keys.GetUserKeys(userId);
        string? recoveryCode = null;

        if (!stored.Exist)
        {
            var (created, code) = Create(password);
            stored = await keys.SetUserKeysIfNone(userId, created);

            // Another login may have saved its pair first. Its recovery code is the one that works.
            if (stored.PublicKey == created.PublicKey)
            {
                recoveryCode = code;
            }
        }

        var privateKey = Open(stored, password);

        await ReplaceServerWrappedTripKeys(userId, stored);

        return new UnlockedKey(privateKey, recoveryCode);
    }

    /// <inheritdoc />
    public async Task<byte[]?> OpenWithPassword(long userId, string password)
    {
        var stored = await keys.GetUserKeys(userId);

        return stored.Exist ? Open(stored, password) : null;
    }

    /// <inheritdoc />
    public async Task<(UserKeys Keys, byte[] PrivateKey)?> OpenWithRecoveryCode(long userId, string recoveryCode)
    {
        var stored = await keys.GetUserKeys(userId);

        if (!stored.Exist)
        {
            return null;
        }

        try
        {
            return (stored, FileCrypto.Open(FileCrypto.KeyFromRecoveryCode(recoveryCode),
                Convert.FromBase64String(stored.RecoveryWrappedPrivateKey), Context(stored)));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public (string WrappedPrivateKey, string KeySalt) WrapWithPassword(UserKeys userKeys, byte[] privateKey,
        string password)
    {
        var salt = FileCrypto.NewSalt();
        var wrapped = FileCrypto.Seal(FileCrypto.KeyFromPassword(password, salt), privateKey, Context(userKeys));

        return (Convert.ToBase64String(wrapped), Convert.ToBase64String(salt));
    }

    /// <inheritdoc />
    public (string WrappedPrivateKey, string RecoveryCode) NewRecoveryCopy(UserKeys userKeys, byte[] privateKey)
    {
        var code = FileCrypto.NewRecoveryCode();
        var wrapped = FileCrypto.Seal(FileCrypto.KeyFromRecoveryCode(code), privateKey, Context(userKeys));

        return (Convert.ToBase64String(wrapped), code);
    }

    /// <inheritdoc />
    public Task<UserKeys> Get(long userId) => keys.GetUserKeys(userId);

    private static byte[] Open(UserKeys userKeys, string password) => FileCrypto.Open(
        FileCrypto.KeyFromPassword(password, Convert.FromBase64String(userKeys.KeySalt)),
        Convert.FromBase64String(userKeys.WrappedPrivateKey),
        Context(userKeys));

    // Copies made while the user had no key pair are rewrapped for it.
    private async Task ReplaceServerWrappedTripKeys(long userId, UserKeys userKeys)
    {
        foreach (var copy in await keys.GetServerWrapped(userId))
        {
            var context = TripKeyService.Context(copy.TripId, userId);
            var tripKey = FileCrypto.Open(serverKey.Value, Convert.FromBase64String(copy.WrappedKey), context);
            var wrapped = FileCrypto.WrapFor(Convert.FromBase64String(userKeys.PublicKey), tripKey, context);

            await keys.ReplaceServerWrapped(new(copy.TripId, userId, Convert.ToBase64String(wrapped)));
        }
    }

    private static string Context(UserKeys userKeys) => $"private-key|{userKeys.PublicKey}";
}
