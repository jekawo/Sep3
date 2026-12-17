using WebApi.Models;
using Proto = Tagalong.Grpc;
using Tagalong.Contracts.DTOs;

namespace WebApi.Extensions;

/// <summary>
/// Maps booking attachment models and booking types
/// between the Web API and gRPC representations.
/// </summary>
public static class BookingAttachmentExtensions
{
    /// <summary>Maps to the gRPC message sent to the data server.</summary>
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

    /// <summary>Maps the gRPC message to the WebApi's model.</summary>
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

    /// <summary>Maps the gRPC message to the WebApi's model.</summary>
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
            UploadedAt = attachment.UploadedAt.ToDateTime(),
            TripId = attachment.TripId,
            WrappedFileKey = attachment.WrappedFileKey
        };
    }
    
    // Maps internal attachment metadata to the public DTO.
    public static BookingAttachmentDto ToDto(
        this BookingAttachment attachment)
    {
        string bookingType = attachment.BookingType
            .ToString()
            .ToLowerInvariant();

        return new BookingAttachmentDto
        {
            Id = attachment.Id,
            BookingId = attachment.BookingId,
            BookingType = bookingType,
            FileName = attachment.FileName,
            ContentType = attachment.ContentType,
            SizeBytes = attachment.SizeBytes,
            UploadedBy = attachment.UploadedBy,
            UploaderName = attachment.UploaderName,
            UploadedAt = attachment.UploadedAt,
            Url = $"/api/file/{bookingType}/{attachment.BookingId}/{attachment.Id}/open"
        };
    }
}