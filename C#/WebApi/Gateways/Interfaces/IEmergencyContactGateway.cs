using WebApi.Models;

namespace WebApi.Gateways.Interfaces;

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
    Task<List<EmergencyContact>> GetByUser(long userId);
    Task<EmergencyContact> Update(
        long userId,
        string currentPhone,
        string name,
        string phone,
        string? relation);
    Task Delete(long userId, string phone);
}