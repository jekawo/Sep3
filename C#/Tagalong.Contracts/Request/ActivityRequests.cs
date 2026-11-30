namespace Tagalong.Contracts.Request;

/// <summary>The trip is given by the route.</summary>
public class CreateActivityRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Location { get; set; }
    public decimal? PricePerPerson { get; set; }
    public string? Category { get; set; }
}

/// <summary>
/// Fields left empty are not changed.
/// </summary>
public class UpdateActivityRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? Location { get; set; }
    public decimal? PricePerPerson { get; set; }
    public string? Category { get; set; }
}
