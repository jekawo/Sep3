using System.Security.Cryptography;
using WebApi.Helpers;

namespace WebApi.Tests.Helpers;

/// <summary>Tests for FileCrypto.</summary>
public class FileCryptoTests
{
    private static readonly byte[] Secret = "the content"u8.ToArray();

    [Fact]
    public void Sealed_data_opens_with_the_same_key_and_context()
    {
        var key = FileCrypto.NewKey();

        var sealedData = FileCrypto.Seal(key, Secret, "context");

        Assert.Equal(Secret, FileCrypto.Open(key, sealedData, "context"));
    }

    [Fact]
    public void Opening_fails_with_the_wrong_key_context_or_changed_data()
    {
        var key = FileCrypto.NewKey();
        var sealedData = FileCrypto.Seal(key, Secret, "context");
        var changed = sealedData.ToArray();
        changed[^1] ^= 1;

        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.Open(FileCrypto.NewKey(), sealedData, "context"));
        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.Open(key, sealedData, "other"));
        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.Open(key, changed, "context"));
        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.Open(key, [1, 2], "context"));
    }

    [Fact]
    public void Only_the_owner_of_the_private_key_can_unwrap()
    {
        var owner = FileCrypto.NewKeyPair();
        var other = FileCrypto.NewKeyPair();
        var tripKey = FileCrypto.NewKey();

        var wrapped = FileCrypto.WrapFor(owner.PublicKey, tripKey, "trip");

        Assert.Equal(tripKey, FileCrypto.Unwrap(owner.PrivateKey, wrapped, "trip"));
        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.Unwrap(other.PrivateKey, wrapped, "trip"));
    }

    [Fact]
    public void The_recovery_code_may_be_typed_in_any_case_and_without_dashes()
    {
        var code = FileCrypto.NewRecoveryCode();

        Assert.Equal(39, code.Length);
        Assert.Equal(FileCrypto.KeyFromRecoveryCode(code),
            FileCrypto.KeyFromRecoveryCode($" {code.Replace("-", " ").ToLowerInvariant()} "));
    }

    [Fact]
    public void An_encrypted_file_is_bound_to_its_stored_name()
    {
        var key = FileCrypto.NewKey();

        var stored = FileCrypto.EncryptFile(key, Secret, "a.pdf");

        Assert.Equal(Secret, FileCrypto.DecryptFile(key, stored, "a.pdf"));
        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.DecryptFile(key, stored, "b.pdf"));
        Assert.ThrowsAny<CryptographicException>(() => FileCrypto.DecryptFile(key, Secret, "a.pdf"));
    }
}
