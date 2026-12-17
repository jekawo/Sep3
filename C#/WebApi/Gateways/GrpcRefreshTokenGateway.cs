using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using WebApi.Gateways.Interfaces;
using WebApi.Models.User;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>Refresh token hashes, stored by the data server.</summary>
public class GrpcRefreshTokenGateway(Proto.RefreshTokenService.RefreshTokenServiceClient client)
    : IRefreshTokenGateway
{
    /// <inheritdoc />
    public async Task Create(StoredRefreshToken token) =>
        await client.CreateRefreshTokenAsync(new Proto.CreateRefreshTokenRequest
        {
            UserId = token.UserId,
            TokenHash = token.TokenHash,
            // Throws if the DateTime is not UTC.
            ExpiresAt = Timestamp.FromDateTime(token.ExpiresAt),
            WrappedPrivateKey = token.WrappedPrivateKey
        });

    /// <inheritdoc />
    public async Task<StoredRefreshToken?> GetByHash(string tokenHash)
    {
        try
        {
            var token = await client.GetRefreshTokenAsync(Hash(tokenHash));

            return new StoredRefreshToken(
                token.UserId, token.TokenHash, token.ExpiresAt.ToDateTime(), token.Used, token.WrappedPrivateKey);
        }
        catch (RpcException exception) when (exception.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryMarkAsUsed(string tokenHash) =>
        (await client.MarkRefreshTokenUsedAsync(Hash(tokenHash))).Marked;

    /// <inheritdoc />
    public async Task Delete(string tokenHash) => await client.DeleteRefreshTokenAsync(Hash(tokenHash));

    /// <inheritdoc />
    public async Task DeleteAllForUser(long userId) =>
        await client.DeleteRefreshTokensForUserAsync(
            new Proto.DeleteRefreshTokensForUserRequest { UserId = userId });

    private static Proto.RefreshTokenHashRequest Hash(string tokenHash) => new() { TokenHash = tokenHash };
}
