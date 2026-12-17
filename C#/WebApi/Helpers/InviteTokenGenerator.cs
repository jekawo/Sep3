using System.Buffers.Text;
using System.Security.Cryptography;

namespace WebApi.Helpers;

/// <summary>Creates the random token of an invite link.</summary>
public static class InviteTokenGenerator
{
    private const int TokenSize = 32;

    // Anyone holding the token can join the trip, so it must be impossible to guess.
    // Base64Url avoids "+", "/" and "=", so the token can be placed directly in a link.
    public static string Generate() =>
        Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenSize));
}
