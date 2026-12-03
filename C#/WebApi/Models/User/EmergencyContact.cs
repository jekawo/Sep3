namespace WebApi.Models;

public record EmergencyContact(long UserId, string Name, string Phone, string? Relation);