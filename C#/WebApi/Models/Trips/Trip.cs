namespace WebApi.Models.Trips;

/// <summary>The little we show about another user.</summary>
public record Participant(long Id, string Name, bool IsDeleted = false);

public record Trip(
    long Id,
    string Title,
    string? Description,
    string? Destination,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    long OrganizerId,
    IReadOnlyList<Participant> Participants);

public record TripUpdate(
    long TripId,
    string Title,
    string? Destination,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Budget);

public record TripCreation(
    string Title,
    string? Description,
    string? Destination,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    long CreatorId);
