using WebApi.Models;

namespace WebApi.Services.Interfaces;

/// <summary>
/// Defines operations for managing booking attachments.
/// </summary>
public interface IFileService
{
    /// <summary>Read before a booking is deleted: afterwards the database no longer knows its files.</summary>
    Task<IReadOnlyList<string>> GetStoredFileNames(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType);

    void DeleteStoredFiles(IEnumerable<string> storedFileNames);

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