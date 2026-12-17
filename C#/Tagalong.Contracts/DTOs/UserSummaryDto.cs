namespace Tagalong.Contracts.DTOs;
/// <summary>The public details of a user.</summary>
public class UserSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}
