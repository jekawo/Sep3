namespace WebApi.Helpers;

/// <summary>
/// The key only the server has. It hides the private key inside the access token, and holds trip
/// keys for users who have no key pair yet.
/// </summary>
public record ServerKey(byte[] Value)
{
    /// <summary>
    /// Reads and checks the server key from configuration. Throws if it is missing or has the wrong size.
    /// </summary>
    public static ServerKey From(IConfiguration configuration)
    {
        var encoded = configuration[Constants.FileServerKey];

        if (string.IsNullOrWhiteSpace(encoded))
        {
            throw new InvalidOperationException($"{Constants.FileServerKey} is not configured.");
        }

        var value = Convert.FromBase64String(encoded);

        return value.Length == FileCrypto.KeySize
            ? new ServerKey(value)
            : throw new InvalidOperationException(
                $"{Constants.FileServerKey} must be {FileCrypto.KeySize} bytes, Base64 encoded.");
    }
}
