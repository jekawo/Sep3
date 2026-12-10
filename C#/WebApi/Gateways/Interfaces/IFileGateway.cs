using WebApi.Models;

namespace WebApi.Gateways.Interfaces;

public interface IFileGateway
{
    Task CheckUploadAccess(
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
}