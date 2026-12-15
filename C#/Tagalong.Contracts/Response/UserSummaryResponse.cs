namespace Tagalong.Contracts.Response;

/// <param name="Name">The username.</param>
public record UserSummaryResponse(long Id, string Name, bool IsDeleted = false);
