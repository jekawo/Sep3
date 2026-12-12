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
    
    Task<IReadOnlyList<BookingAttachment>> GetForBooking(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType);

    Task<(Stream Content, BookingAttachment Attachment)> Open(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        long attachmentId);
    
    Task Delete(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        long attachmentId);
}