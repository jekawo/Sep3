namespace Tagalong.Contracts.DTOs;

/// <summary>An accommodation booking as shown by the client.</summary>
public class StayBookingDto
{
    public int Id { get; set; }
    public int TripId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }

    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }

    public string? Reference { get; set; }
    public decimal? Price { get; set; }
    public string? Comment { get; set; }

    public UserSummaryDto CreatedBy { get; set; } = new();

    public List<UserSummaryDto> Guests { get; set; } = new();
}