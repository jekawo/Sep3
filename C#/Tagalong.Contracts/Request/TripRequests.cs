namespace Tagalong.Contracts.Request;

/// <summary>A new trip.</summary>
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

/// <summary>
/// Replaces the trip's details; the trip is given by the route. A field left out is cleared.
/// The description is not part of it and stays as it is.
/// </summary>
public class UpdateTripRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Destination { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal? Budget { get; set; }
}

/// <summary>The caller's own budget for a trip. The trip is given by the route.</summary>
public class SetBudgetRequest
{
    /// <summary>Left out or null removes the budget.</summary>
    public decimal? Budget { get; set; }
}
