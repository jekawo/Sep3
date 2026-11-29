using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Tagalong.Client.Helpers;

public static class JwtHelper
{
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