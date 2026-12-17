using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WebApi.Gateways.Interfaces;
using WebApi.Helpers;
using Tagalong.Contracts.Response;
using WebApi.Models.User;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>
/// Issues, renews and ends login sessions: short-lived access tokens and single-use refresh tokens.
/// </summary>
public class AuthenticationService(
    IConfiguration configuration,
    IUserGateway users,
    IRefreshTokenGateway refreshTokens,
    ServerKey serverKey,
    RevokedSessions revokedSessions) : IAuthenticationService
{
    private const string KeyPurpose = "tagalong/refresh-key";
    private const string KeyContext = "refresh-token";

    // The access token (JWT) is short-lived. The client uses the longer-lived refresh token
    // to get a new one without asking for the password again.
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    /// <inheritdoc />
    public async Task<LoginResponse> CreateLogin(User user, byte[] privateKey)
    {
        // UTC, because token lifetimes are compared in UTC regardless of the server's time zone.
        var now = DateTime.UtcNow;
        var expiry = now.Add(Constants.AccessTokenLifetime);
        var refreshExpiry = now.Add(RefreshTokenLifetime);
        var refreshToken = RefreshTokenGenerator.Generate();

        await refreshTokens.Create(new StoredRefreshToken(
            user.Id, RefreshTokenGenerator.Hash(refreshToken), refreshExpiry,
            // Only the token's hash is stored, so the database alone cannot open this.
            WrappedPrivateKey: Convert.ToBase64String(FileCrypto.Seal(
                FileCrypto.KeyFromSecret(refreshToken, KeyPurpose), privateKey, KeyContext))));

        return new LoginResponse
        {
            Token = GenerateJwt(user, privateKey, now, expiry),
            Expiry = expiry,
            RefreshToken = refreshToken,
            RefreshTokenExpiry = refreshExpiry
        };
    }

    /// <inheritdoc />
    public async Task<LoginResponse?> Refresh(string refreshToken)
    {
        var hash = RefreshTokenGenerator.Hash(refreshToken);
        var stored = await refreshTokens.GetByHash(hash);

        if (stored is null)
        {
            return null;
        }

        // Each refresh token works once. If one comes back a second time, two parties hold it and we
        // cannot know which is the real user, so all of the user's refresh tokens are removed.
        if (stored.Used)
        {
            await refreshTokens.DeleteAllForUser(stored.UserId);
            return null;
        }

        if (stored.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        // A session from before keys existed has none, so the password is needed again.
        if (OpenKey(refreshToken, stored.WrappedPrivateKey) is not { } privateKey)
        {
            return null;
        }

        // False means another request used the token after we read it, which is also reuse.
        if (!await refreshTokens.TryMarkAsUsed(hash))
        {
            await refreshTokens.DeleteAllForUser(stored.UserId);
            return null;
        }

        // Read the user again, so the new access token has the current username.
        var user = await users.GetById(stored.UserId);

        return user is null ? null : await CreateLogin(user, privateKey);
    }

    /// <inheritdoc />
    public async Task<long?> Logout(string refreshToken)
    {
        var hash = RefreshTokenGenerator.Hash(refreshToken);
        var stored = await refreshTokens.GetByHash(hash);

        if (stored is null)
        {
            return null;
        }

        // Logging out ends every session of the user, on all devices.
        await refreshTokens.DeleteAllForUser(stored.UserId);
        revokedSessions.Revoke(stored.UserId);

        return stored.UserId;
    }

    private static byte[]? OpenKey(string refreshToken, string wrapped)
    {
        if (wrapped.Length == 0)
        {
            return null;
        }

        try
        {
            return FileCrypto.Open(FileCrypto.KeyFromSecret(refreshToken, KeyPurpose),
                Convert.FromBase64String(wrapped), KeyContext);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private string GenerateJwt(User user, byte[] privateKey, DateTime issuedAt, DateTime expiry)
    {
        // Symmetric: the same secret key both signs the token and verifies it later.
        // For HMAC-SHA256 the key must be at least 32 bytes long.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration[Constants.JwtKey]!));

        var descriptor = new SecurityTokenDescriptor()
        {
            Issuer = configuration[Constants.JwtIssuer],
            Audience = configuration[Constants.JwtAudience],
            // Claims are facts about the user, available through "User" in controllers on later requests.
            // The token is signed, not encrypted: anyone holding it can read the claims,
            // but changing them breaks the signature. Never put secrets in here.
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                KeyClaim.Create(serverKey, user.Id, privateKey)
            ]),
            // RevokedSessions compares this to the logout time.
            IssuedAt = issuedAt,
            Expires = expiry,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
