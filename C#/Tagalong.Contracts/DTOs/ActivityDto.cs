using System.Text.Json.Serialization;
namespace Tagalong.Contracts.DTOs;
/// <summary>A trip activity with its votes, as shown by the client.</summary>
public class ActivityDto
{
    public int Id { get; set; }
    public int TripId { get; set; }
    [JsonPropertyName("title")]
    public string Name { get; set; } = string.Empty; 
    
    public string? Description { get; set; }
    public string? Link { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? StartTime { get; set; } 
    public TimeOnly? EndTime { get; set; }
    public string? Location { get; set; }
    public decimal? PricePerPerson { get; set; }
    
    public string? Category { get; set; }
    public UserSummaryDto SuggestedBy { get; set; } = new();
    public int VoteCount { get; set; }
    public bool HasCurrentUserVoted { get; set; }
    public List<UserSummaryDto> Voters { get; set; } = new();
}
