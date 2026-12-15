using WebApi.Models;

namespace WebApi.Gateways.Interfaces;

/// <summary>
/// Defines the contract for accessing booking attachment
/// metadata and checking upload permissions.
/// </summary>
public interface IFileGateway
{
    /// <returns>The trip the booking belongs to.</returns>
    Task<long> CheckUploadAccess(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType);

    Task<BookingAttachment> Create(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        StoredFile file);

    Task<IReadOnlyList<BookingAttachment>> GetForBooking(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType);

    Task<BookingAttachment> GetById(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        long attachmentId);
    
    Task<string> Delete(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        long attachmentId);
}