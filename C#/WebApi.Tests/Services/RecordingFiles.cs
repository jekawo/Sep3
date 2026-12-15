using Microsoft.AspNetCore.Http;
using WebApi.Models;
using WebApi.Services.Interfaces;

namespace WebApi.Tests.Services;

// Remembers which stored files were deleted. The rest is not what these tests are about.
internal sealed class RecordingFiles : IFileService
{
    public List<string> Deleted { get; } = [];

    public void DeleteStoredFiles(IEnumerable<string> storedFileNames) => Deleted.AddRange(storedFileNames);

    public Task<IReadOnlyList<string>> GetStoredFileNames(
        long userId, long bookingId, AttachmentBookingType bookingType) => throw new NotImplementedException();

    public Task<BookingAttachment> Upload(
        long userId, long bookingId, AttachmentBookingType bookingType, IFormFile file) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<BookingAttachment>> GetForBooking(
        long userId, long bookingId, AttachmentBookingType bookingType) => throw new NotImplementedException();

    public Task<(Stream Content, BookingAttachment Attachment)> Open(
        long userId, long bookingId, AttachmentBookingType bookingType, long attachmentId) =>
        throw new NotImplementedException();

    public Task Delete(long userId, long bookingId, AttachmentBookingType bookingType, long attachmentId) =>
        throw new NotImplementedException();
}
