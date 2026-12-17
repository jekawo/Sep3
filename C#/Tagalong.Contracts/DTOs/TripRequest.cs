using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
namespace Tagalong.Contracts.DTOs;

/// <summary>The fields entered when creating or editing a trip.</summary>
public class TripRequest
{
    [Required]
    [JsonPropertyName("title")]
    public string Name { get; set; } = string.Empty;
    public string? Destination { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [Range(0, double.MaxValue,  ErrorMessage = "Budget cannot be negative.")]
    public decimal? Budget { get; set; }
}