using Tagalong.Contracts.DTOs;

namespace Tagalong.Contracts.Request;

/// <summary>
/// The trip is given by the route. The creator is the logged-in user.
/// Files are not part of this request: they are uploaded one by one after the booking exists.
/// </summary>
public class CreateTravelBookingRequest
{
    public TravelKind Kind { get; set; }

    // Nullable, so a request without a transport is reported instead of silently becoming Train.
    public TransportType? Transport { get; set; }

    public string From { get; set; } = string.Empty;
    public string? To { get; set; }

    public DateOnly? Date { get; set; }
    public TimeOnly? DepartureTime { get; set; }
    public TimeOnly? ArrivalTime { get; set; }

    public string? Place { get; set; }

    /// <summary>Ignored (saved as empty) when Kind is Agreement.</summary>
    public string? Reference { get; set; }

    public string? Comment { get; set; }

    /// <summary>The trip members ticked in "Who's travelling". At least one.</summary>
    public List<long> TravellerIds { get; set; } = [];
}

/// <summary>The new values of a travel booking.</summary>
public class UpdateTravelBookingRequest : CreateTravelBookingRequest
{
}
