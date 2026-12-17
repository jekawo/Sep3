using System.ComponentModel.DataAnnotations;

namespace Tagalong.Contracts.Request;

/// <summary>A new accommodation booking.</summary>
public class CreateStayBookingRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    [Required]
    public DateOnly? CheckIn { get; set; }
    [Required]
    public DateOnly? CheckOut { get; set; }
    public string? Reference { get; set; }
    [Range(0, double.MaxValue)]
    public decimal? Price { get; set; }
    public string? Comment { get; set; }
    [MinLength(1, ErrorMessage = "Select at least one guest.")]
    public List<long> GuestIds { get; set; } = new();
}

/// <summary>The new values of an accommodation booking.</summary>
public class UpdateStayBookingRequest : CreateStayBookingRequest
{
}