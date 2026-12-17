namespace WebApi.Models.Trips;

// Named TripActivity to avoid clashing with System.Diagnostics.Activity and the Activity controller.
public class TripActivity
{
    public long Id { get; set; }
    public long TripId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? Link { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Location { get; set; }
    public decimal? PricePerPerson { get; set; }
    public string? Category { get; set; }
    public required Participant SuggestedBy { get; set; }
    public IReadOnlyList<Participant> Upvoters { get; set; } = [];
}

/// <summary>The values of a new activity.</summary>
public record ActivityCreation(
    long TripId,
    string Title,
    string? Description,
    string? Link,
    DateOnly? Date,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Location,
    decimal? PricePerPerson,
    string? Category);
