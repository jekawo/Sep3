namespace WebApi.Models;

/// <summary>A user's emergency contact.</summary>
public record EmergencyContact(long UserId, string Name, string Phone, string? Relation);