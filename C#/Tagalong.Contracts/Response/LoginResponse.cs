namespace Tagalong.Contracts.Response;

/// <summary>The tokens and user details returned after logging in.</summary>
public class LoginResponse
{
    public required string Token { get; set; }
    public DateTime Expiry { get; set; }
    public required string RefreshToken { get; set; }
    public DateTime RefreshTokenExpiry { get; set; }

    /// <summary>Set only at the first login of a user who registered before recovery codes.</summary>
    public string? RecoveryCode { get; set; }
}
