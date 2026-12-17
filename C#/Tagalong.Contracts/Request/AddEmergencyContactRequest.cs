namespace Tagalong.Contracts.Request;

/// <summary>A new emergency contact.</summary>
public class AddEmergencyContactRequest
{
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Relation { get; set; }
}