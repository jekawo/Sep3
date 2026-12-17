using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Tagalong.Client.Helpers;

/// <summary>Reads the claims of an access token on the client. It does not validate the token.</summary>
public static class JwtHelper
{
    /// <summary>Returns the token's claims.</summary>
    public static IEnumerable<Claim> GetClaims(string token)
    {
        var handler = new JwtSecurityTokenHandler();

        var jwtToken = handler.ReadJwtToken(token);

        return jwtToken.Claims.Select(claim =>
            new Claim(
                handler.InboundClaimTypeMap.TryGetValue(
                    claim.Type, out var mappedType)
                    ? mappedType
                    : claim.Type,
                claim.Value));
    }
}