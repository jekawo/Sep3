namespace WebApi.Models.Trips;

/// <summary>An accommodation booking.</summary>
public class StayBooking
{
    public long Id { get; set; }
    public long TripId { get; set; }
    public required string Name { get; set; }
    public string? Address { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public string? Reference { get; set; }
    public decimal? Price { get; set; }
    public string? Comment { get; set; }
    public required Participant CreatedBy { get; set; }
    public IReadOnlyList<Participant> Guests { get; set; } = [];
}

/// <summary>The values of a new stay.</summary>
public record StayBookingCreation(
    long TripId,
    string Name,
    string? Address,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string? Reference,
    decimal? Price,
    string? Comment,
    long CreatedBy,
    IReadOnlyList<long> GuestIds);

/// <summary>The new values of an existing stay.</summary>
public record StayBookingUpdate(
    long StayId,
    string Name,
    string? Address,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string? Reference,
    decimal? Price,
    string? Comment,
    IReadOnlyList<long> GuestIds);