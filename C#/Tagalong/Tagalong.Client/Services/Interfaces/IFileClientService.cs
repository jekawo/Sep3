using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services.Interfaces;

/// <summary>
/// Defines client operations for uploading,
/// listing and retrieving booking attachments.
/// </summary>
public interface IFileClientService
{
    Task<BookingAttachmentDto> UploadAsync(
        string bookingType,
        long bookingId,
        string fileName,
        string contentType,
        byte[] content);

    Task<List<BookingAttachmentDto>> GetForBookingAsync(
        string bookingType,
        long bookingId);

    Task<byte[]> OpenAsync(
        string bookingType,
        long bookingId,
        long attachmentId);
    
    Task DeleteAsync(
        string bookingType,
        long bookingId,
        long attachmentId);
}