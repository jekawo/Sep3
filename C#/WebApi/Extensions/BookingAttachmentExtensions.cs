using WebApi.Models;
using Proto = Tagalong.Grpc;

namespace WebApi.Extensions;

/// <summary>
/// Maps booking attachment models and booking types
/// between the Web API and gRPC representations.
/// </summary>
public static class BookingAttachmentExtensions
{
    public static Proto.AttachmentBookingType ToProto(
        this AttachmentBookingType bookingType)
    {
        return bookingType switch
        {
            AttachmentBookingType.Stay =>
                Proto.AttachmentBookingType.Stay,

            AttachmentBookingType.Travel =>
                Proto.AttachmentBookingType.Travel,

            _ => throw new ArgumentException(
                "Invalid booking type.")
        };
    }

    public static AttachmentBookingType ToModel(
        this Proto.AttachmentBookingType bookingType)
    {
        return bookingType switch
        {
            Proto.AttachmentBookingType.Stay =>
                AttachmentBookingType.Stay,

            Proto.AttachmentBookingType.Travel =>
                AttachmentBookingType.Travel,

            _ => throw new ArgumentException(
                "Invalid booking type.")
        };
    }

    public static BookingAttachment ToModel(
        this Proto.BookingAttachment attachment)
    {
        return new BookingAttachment
        {
            Id = attachment.Id,
            BookingId = attachment.BookingId,
            BookingType = attachment.BookingType.ToModel(),
            FileName = attachment.FileName,
            StoredFileName = attachment.StoredFileName,
            ContentType = attachment.ContentType,
            SizeBytes = attachment.SizeBytes,
            UploadedBy = attachment.UploadedBy,
            UploaderName = attachment.UploaderName,
            UploadedAt = attachment.UploadedAt.ToDateTime()
        };
    }
}