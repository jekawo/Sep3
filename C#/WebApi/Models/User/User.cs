namespace WebApi.Models.User;

/// <summary>A user account as read from the data server.</summary>
public class User
{
    public long Id { get; set; }
    public required string Username { get; set; }
    public required string Email { get; set; }

    /// <summary>The display name. Null for users created before names existed.</summary>
    public string? Name { get; set; }

    /// <summary>Base64 encoded.</summary>
    public required string PasswordHash { get; set; }

    /// <summary>Base64 encoded.</summary>
    public required string Salt { get; set; }
}
