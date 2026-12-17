namespace Tagalong.Contracts.DTOs;

/// <summary>A person to call in an emergency.</summary>
public record EmergencyContactDto(string Name, string Phone, string? Relation);