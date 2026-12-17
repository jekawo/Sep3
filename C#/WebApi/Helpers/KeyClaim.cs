using System.Security.Claims;
using System.Security.Cryptography;

namespace WebApi.Helpers;

/// <summary>
/// The user's private key inside the access token. The token is only signed, so anyone holding it
/// can read its claims: the key is encrypted with the server's key.
/// </summary>
public static class KeyClaim
{
    public const string Type = "fk";

    /// <summary>Builds the token claim that carries the user's private key, encrypted with the server key.</summary>
    public static Claim Create(ServerKey serverKey, long userId, byte[] privateKey) =>
        new(Type, Convert.ToBase64String(FileCrypto.Seal(serverKey.Value, privateKey, Context(userId))));

    /// <returns>Null if the token has no key, or one this server cannot read.</returns>
    public static byte[]? Read(ServerKey serverKey, ClaimsPrincipal principal)
    {
        var claim = principal.FindFirst(Type)?.Value;

        if (claim is null || !long.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            return null;
        }

        try
        {
            return FileCrypto.Open(serverKey.Value, Convert.FromBase64String(claim), Context(userId));
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            return null;
        }
    }

    private static string Context(long userId) => $"claim|{userId}";
}
