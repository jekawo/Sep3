namespace Tagalong.Contracts.Request;

public class CreateTripRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Destination { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    /// <summary>Optional. Stored and returned, no calculations are made with it.</summary>
    public decimal? Budget { get; set; }
}
