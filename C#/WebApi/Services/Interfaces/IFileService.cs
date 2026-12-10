using WebApi.Models;

namespace WebApi.Services.Interfaces;

/// <summary>
/// Defines operations for managing booking attachments.
/// </summary>
public interface IFileService
{
    Task<BookingAttachment> Upload(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        IFormFile file);
}