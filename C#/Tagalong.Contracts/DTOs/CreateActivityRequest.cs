using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;

namespace Tagalong.Contracts.DTOs;
/// <summary>The fields of a new activity.</summary>
public class CreateActivityRequest
{
    [Required(ErrorMessage = "Activity name is required")]
    [JsonPropertyName("title")]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Link { get; set; }
    public DateOnly? Date { get; set; } 
    public TimeOnly?  StartTime{ get; set; }
    public TimeOnly?  EndTime{ get; set; }
    public string? Location { get; set; }
    
    [Range(0, double.MaxValue,ErrorMessage = "Price cannot be negative.")] 
    public decimal? PricePerPerson { get; set; }
    public string? Category { get; set; }
}
