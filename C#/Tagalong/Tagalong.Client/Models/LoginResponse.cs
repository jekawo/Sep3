namespace Tagalong.Client.Models;

/// <summary>A token returned after logging in.</summary>
public class LoginResponse
{
    public string Token { get; set; } = string.Empty;

    public DateTime Expiry { get; set; }

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime RefreshTokenExpiry { get; set; }

    /// <summary>Set only at the first login of a user who registered before recovery codes.</summary>
    public string? RecoveryCode { get; set; }
    
}