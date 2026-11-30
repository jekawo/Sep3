namespace Tagalong.Client.Models;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;

    public DateTime Expiry { get; set; }

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime RefreshTokenExpiry { get; set; }
    
}