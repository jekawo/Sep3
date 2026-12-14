namespace Tagalong.Contracts.Response;

/// <summary>The logged-in user's own account details.</summary>
/// <param name="Name">The display name, or null if the user has none.</param>
public record UserResponse(long Id, string Username, string Email, string? Name);
