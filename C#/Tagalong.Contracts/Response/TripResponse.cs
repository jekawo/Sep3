namespace Tagalong.Contracts.Response;

/// <param name="OrganizerId">The user who created the trip.</param>
/// <param name="Participants">All members of the trip, including the organizer.</param>
public record TripResponse(
    long Id,
    string Title,
    string? Description,
    string? Destination,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    long OrganizerId,
    IReadOnlyList<UserSummaryResponse> Participants);
