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

    /// <summary>Removes the physical files. Failures are logged, not thrown.</summary>
    void DeleteStoredFiles(IEnumerable<string> storedFileNames);

    /// <summary>Validates, encrypts and stores a file on a booking.</summary>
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