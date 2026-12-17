using System.Security.Cryptography;
using System.Text;

namespace WebApi.Helpers;

/// <summary>
/// The cryptography behind encrypted attachments. See docs/file-encryption-design.md:
/// a password or recovery code opens the user's private key, which opens the trip key,
/// which opens the key of each file.
/// </summary>
public static class FileCrypto
{
    public const int KeySize = 32;

    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int SaltSize = 32;
    private const int Iterations = 600000;
    private const int RecoveryCodeBytes = 16;
    private const int RecoveryCodeGroup = 4;
    private const byte FileVersion = 1;

    /// <summary>A new random 256-bit key.</summary>
    public static byte[] NewKey() => RandomNumberGenerator.GetBytes(KeySize);

    /// <summary>A new random salt for password key derivation.</summary>
    public static byte[] NewSalt() => RandomNumberGenerator.GetBytes(SaltSize);

    /// <summary>AES-GCM. The result is nonce, tag and ciphertext.</summary>
    /// <param name="context">Not secret and not stored. Opening fails unless the same value is given.</param>
    public static byte[] Seal(byte[] key, ReadOnlySpan<byte> plaintext, string context)
    {
        var result = new byte[NonceSize + TagSize + plaintext.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plaintext, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize),
            Encoding.UTF8.GetBytes(context));

        return result;
    }

    /// <exception cref="CryptographicException">Wrong key or context, or the data was changed.</exception>
    public static byte[] Open(byte[] key, ReadOnlySpan<byte> sealedData, string context)
    {
        if (sealedData.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("The encrypted data is too short.");
        }

        var plaintext = new byte[sealedData.Length - NonceSize - TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(sealedData[..NonceSize], sealedData[(NonceSize + TagSize)..],
            sealedData.Slice(NonceSize, TagSize), plaintext, Encoding.UTF8.GetBytes(context));

        return plaintext;
    }

    // Passwords are guessable, so deriving the key is made slow. The salt here must never be the
    // salt of the password hash: the key would then equal the start of the stored hash.
    public static byte[] KeyFromPassword(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, KeySize);

    /// <summary>For secrets that are already random, such as tokens and recovery codes.</summary>
    /// <param name="purpose">Keeps keys made from one secret for different uses apart.</param>
    public static byte[] KeyFromSecret(string secret, string purpose) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret), KeySize,
            info: Encoding.UTF8.GetBytes(purpose));

    /// <summary>A random code the user can write down, such as "1A2B-3C4D-...".</summary>
    public static string NewRecoveryCode()
    {
        var hex = Convert.ToHexString(RandomNumberGenerator.GetBytes(RecoveryCodeBytes));

        return string.Join('-', hex.Chunk(RecoveryCodeGroup).Select(group => new string(group)));
    }

    /// <summary>The code as typed by a user: case, spaces and dashes do not matter.</summary>
    public static byte[] KeyFromRecoveryCode(string code) =>
        KeyFromSecret(new string(code.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray()),
            "tagalong/recovery-key");

    /// <summary>A new P-256 key pair: the public key and the private key.</summary>
    public static (byte[] PublicKey, byte[] PrivateKey) NewKeyPair()
    {
        using var keys = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);

        return (keys.ExportSubjectPublicKeyInfo(), keys.ExportPkcs8PrivateKey());
    }

    /// <summary>Encrypts a key so that only the holder of the matching private key can read it.</summary>
    public static byte[] WrapFor(byte[] publicKey, byte[] key, string context)
    {
        using var recipient = ECDiffieHellman.Create();
        recipient.ImportSubjectPublicKeyInfo(publicKey, out _);

        // A new key pair every time. Its public half is stored with the result.
        using var ephemeral = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var ephemeralPublic = ephemeral.ExportSubjectPublicKeyInfo();

        var sealedKey = Seal(SharedKey(ephemeral, recipient.PublicKey), key, context);

        return [(byte)ephemeralPublic.Length, .. ephemeralPublic, .. sealedKey];
    }

    /// <summary>Opens a key wrapped for this private key.</summary>
    public static byte[] Unwrap(byte[] privateKey, byte[] wrapped, string context)
    {
        if (wrapped.Length == 0 || wrapped.Length <= wrapped[0] + 1)
        {
            throw new CryptographicException("The wrapped key is too short.");
        }

        using var recipient = ECDiffieHellman.Create();
        recipient.ImportPkcs8PrivateKey(privateKey, out _);

        using var ephemeral = ECDiffieHellman.Create();
        ephemeral.ImportSubjectPublicKeyInfo(wrapped.AsSpan(1, wrapped[0]), out _);

        return Open(SharedKey(recipient, ephemeral.PublicKey), wrapped.AsSpan(1 + wrapped[0]), context);
    }

    /// <summary>Encrypts a file into its on-disk format: a version byte followed by the sealed content.</summary>
    public static byte[] EncryptFile(byte[] fileKey, ReadOnlySpan<byte> content, string storedFileName) =>
        [FileVersion, .. Seal(fileKey, content, storedFileName)];

    /// <summary>Reads the on-disk format back into the plain file content.</summary>
    public static byte[] DecryptFile(byte[] fileKey, byte[] stored, string storedFileName)
    {
        if (stored.Length == 0 || stored[0] != FileVersion)
        {
            throw new CryptographicException("Unknown file format.");
        }

        return Open(fileKey, stored.AsSpan(1), storedFileName);
    }

    private static byte[] SharedKey(ECDiffieHellman own, ECDiffieHellmanPublicKey other) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, own.DeriveRawSecretAgreement(other), KeySize,
            info: "tagalong/trip-key"u8.ToArray());
}
