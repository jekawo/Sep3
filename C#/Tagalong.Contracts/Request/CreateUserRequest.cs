namespace Tagalong.Contracts.Request;

/// <summary>Registration details.</summary>
public class CreateUserRequest
{
    /// <summary>The display name, e.g. "Katalina Haritova".</summary>
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

/// <summary>
/// Fields left empty are not changed. <see cref="PreviousPassword"/> is always required.
/// </summary>
public class UpdateUserRequest
{
    public string? Name { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? Email { get; set; }
    public string PreviousPassword { get; set; } = string.Empty;
}

/// <summary>Credentials for logging in.</summary>
public class LoginRequest
{
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>Resets a forgotten password with the recovery code.</summary>
public class RecoverAccountRequest
{
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string RecoveryCode { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>Asks for a new recovery code. Requires the password.</summary>
public class NewRecoveryCodeRequest
{
    public string Password { get; set; } = string.Empty;
}

/// <summary>A refresh token, for refreshing or ending a session.</summary>
public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

/// <summary>Confirms account deletion with the password.</summary>
public class DeleteUserRequest
{
    public string Password { get; set; } = string.Empty;
}
