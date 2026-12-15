namespace Tagalong.Contracts.Request;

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

public class LoginRequest
{
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RecoverAccountRequest
{
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string RecoveryCode { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class NewRecoveryCodeRequest
{
    public string Password { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class DeleteUserRequest
{
    public string Password { get; set; } = string.Empty;
}
