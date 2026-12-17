namespace WebApi;

/// <summary>Names of configuration keys and other fixed values used across the WebApi.</summary>
public class Constants
{
    // Configuration keys, not the values themselves. The colon steps into a nested JSON object,
    // so "Jwt:Key" reads the "Key" property inside the "Jwt" section of appsettings.json.
    public const string JwtIssuer = "Jwt:Issuer";
    public const string JwtKey = "Jwt:Key";
    public const string JwtAudience = "Jwt:Audience";
    public const string FileServerKey = "FileKeys:ServerKey";

    public const string HubPath = "/hub";
    public const string RecoveryRateLimit = "recovery";

    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);

    // How long after expiry a token is still accepted, to allow for clock differences.
    public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);
}
