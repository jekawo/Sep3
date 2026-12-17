namespace WebApi.Models.Trips;

/// <summary>The little we show about another user.</summary>
public record Participant(long Id, string Name, bool IsDeleted = false);

/// <summary>A trip and its members.</summary>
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

/// <summary>The new values of an existing trip.</summary>
public record TripUpdate(
    long TripId,
    string Title,
    string? Destination,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Budget);

/// <summary>The values of a new trip.</summary>
public record TripCreation(
    string Title,
    string? Description,
    string? Destination,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    long CreatorId);
