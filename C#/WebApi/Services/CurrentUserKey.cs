using WebApi.Helpers;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

/// <summary>Reads the caller's private key from the access token of the current request.</summary>
public class CurrentUserKey(IHttpContextAccessor accessor, ServerKey serverKey) : ICurrentUserKey
{
    // Requests without a readable key are rejected during authentication, so this does not happen
    // behind [Authorize].
    public byte[] PrivateKey =>
        (accessor.HttpContext is { } context ? KeyClaim.Read(serverKey, context.User) : null)
        ?? throw new InvalidOperationException("The request has no user key.");
}
