
using WebApi.Extensions;
using WebApi.Gateways.Interfaces;
using WebApi.Models;
using Proto = Tagalong.Grpc;

namespace WebApi.Gateways;

/// <summary>
/// Implements the file gateway using gRPC communication
/// with the Java data server.
/// </summary>
public class GrpcFileGateway(
    Proto.BookingAttachmentService.BookingAttachmentServiceClient client)
    : IFileGateway
{
    /// <inheritdoc />
    public async Task<long> CheckUploadAccess(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType)
    {
        var response = await client.CheckUploadAccessAsync(
            new Proto.CheckUploadAccessRequest
            {
                RequestingUserId = userId,
                BookingId = bookingId,
                BookingType = bookingType.ToProto()
            });

        return response.TripId;
    }

    /// <inheritdoc />
    public async Task<BookingAttachment> Create(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        StoredFile file)
    {
        var response = await client.CreateAttachmentAsync(
            new Proto.CreateAttachmentRequest
            {
                RequestingUserId = userId,
                BookingId = bookingId,
                BookingType = bookingType.ToProto(),
                FileName = file.FileName,
                StoredFileName = file.StoredFileName,
                ContentType = file.ContentType,
                SizeBytes = file.SizeBytes,
                WrappedFileKey = file.WrappedFileKey
            });

        return response.ToModel();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BookingAttachment>> GetForBooking(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType)
    {
        var response = await client.ListAttachmentsAsync(
            new Proto.ListAttachmentsRequest
            {
                RequestingUserId = userId,
                BookingId = bookingId,
                BookingType = bookingType.ToProto()
            });

        return response.Attachments
            .Select(attachment => attachment.ToModel())
            .ToList();
    }

    /// <inheritdoc />
    public async Task<BookingAttachment> GetById(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        long attachmentId)
    {
        var response = await client.GetAttachmentAsync(
            new Proto.GetAttachmentRequest
            {
                RequestingUserId = userId,
                BookingId = bookingId,
                BookingType = bookingType.ToProto(),
                AttachmentId = attachmentId
            });

        return response.ToModel();
    }
    
    
    // Deletes attachment metadata and returns the internal storage reference.
    public async Task<string> Delete(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        long attachmentId)
    {
        var response = await client.DeleteAttachmentAsync(
            new Proto.DeleteAttachmentRequest
            {
                RequestingUserId = userId,
                BookingId = bookingId,
                BookingType = bookingType.ToProto(),
                AttachmentId = attachmentId
            });

        return response.StoredFileName;
    }
    
    
}
