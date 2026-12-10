using System.Text.Json.Serialization;

namespace Tagalong.Contracts.DTOs;

/// <summary>Figma "This is a": a paid booking (ticket, reference) or an agreement (a meet-up plan).</summary>
// Sent as "Booking" / "Agreement" in JSON instead of 0 / 1.
[JsonConverter(typeof(JsonStringEnumConverter<TravelKind>))]
public enum TravelKind
{
    Booking,
    Agreement
}

/// <summary>How the group travels. Sent as text in JSON, e.g. "Train".</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TransportType>))]
public enum TransportType
{
    Train,
    Flight,
    Bus,
    Car,
    Ferry,
    Walk,
    Other
}

/// <summary>One card on the Bookings → Travel list.</summary>
public class TravelBookingDto
{
    public int Id { get; set; }
    public int TripId { get; set; }

    public TravelKind Kind { get; set; }
    public TransportType Transport { get; set; }

    /// <summary>Where you start, or where you meet, e.g. "Copenhagen H".</summary>
    public string From { get; set; } = string.Empty;

    /// <summary>Empty for a meet-up at one place, e.g. "Meet at Copenhagen H".</summary>
    public string? To { get; set; }

    public DateOnly Date { get; set; }

    /// <summary>Departure, or the meeting time for an agreement.</summary>
    public TimeOnly? DepartureTime { get; set; }

    public TimeOnly? ArrivalTime { get; set; }

    /// <summary>Platform, gate or meeting point, e.g. "Platform 5 · Car 12, seats 41–44".</summary>
    public string? Place { get; set; }

    /// <summary>Only for bookings, e.g. "DSB-4471".</summary>
    public string? Reference { get; set; }

    public string? Comment { get; set; }

    public UserSummaryDto CreatedBy { get; set; } = new();

    /// <summary>The trip members ticked in "Who's travelling".</summary>
    public List<UserSummaryDto> Travellers { get; set; } = new();

    public List<TravelFileDto> Files { get; set; } = new();
}

/// <summary>A file attached to a travel booking, e.g. the booking confirmation as a PDF.</summary>
public class TravelFileDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Where the browser can open the file.</summary>
    public string Url { get; set; } = string.Empty;
}
