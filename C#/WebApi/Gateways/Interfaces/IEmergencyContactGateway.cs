using WebApi.Models;

namespace WebApi.Gateways.Interfaces;

/// <summary>Access to emergency contacts in the data server.</summary>
public interface IEmergencyContactGateway
{
    Task<EmergencyContact> Add(
        long userId,
        string name,
        string phone,
        string? relation);
    Task<List<ParticipantEmergencyContacts>> GetByTrip(
        long tripId,
        long requestingUserId);
    /// <summary>Lists a user's contacts.</summary>
    Task<List<EmergencyContact>> GetByUser(long userId);
    Task<EmergencyContact> Update(
        long userId,
        string currentPhone,
        string name,
        string phone,
        string? relation);
    /// <summary>Deletes the user's contact with the given phone number.</summary>
    Task Delete(long userId, string phone);
}