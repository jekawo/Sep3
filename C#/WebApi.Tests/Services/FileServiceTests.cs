
using Grpc.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Gateways.Interfaces;
using WebApi.Models;
using WebApi.Services;
using WebApi.Services.Interfaces;
using WebApi.Helpers;

namespace WebApi.Tests.Services;

/// <summary>Tests for FileService.</summary>
public class FileServiceTests : IDisposable
{
    private readonly string storagePath =
        Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    private readonly FakeGateway gateway = new();

    private readonly FileService service;

    public FileServiceTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["FileStorage:Path"] = storagePath
            })
            .Build();

        service = new FileService(
            configuration,
            new TestEnvironment(),
            gateway,
            new FakeTripKeys(),
            NullLogger<FileService>.Instance);
    }

    private static IFormFile CreateFile(
        string fileName,
        string contentType,
        byte[] content)
    {
        return new FormFile(
            new MemoryStream(content),
            0,
            content.Length,
            "file",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static byte[] PdfContent()
    {
        return "%PDF-1.7\nTest content"u8.ToArray();
    }

    private void AssertNoStoredFiles()
    {
        Assert.True(
            !Directory.Exists(storagePath) ||
            !Directory.EnumerateFiles(storagePath).Any());
    }

    [Theory]
    [InlineData("test.txt", "text/plain")]
    [InlineData("test.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    public async Task Upload_RejectsUnsupportedExtension(
        string fileName,
        string contentType)
    {
        var file = CreateFile(
            fileName, contentType, PdfContent());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.Upload(
                4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(0, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Upload_RejectsEmptyFile()
    {
        var file = CreateFile(
            "empty.pdf", "application/pdf", []);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.Upload(
                4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(0, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Upload_RejectsFileAboveSizeLimit()
    {
        var content = new byte[5 * 1024 * 1024 + 1];

        PdfContent().CopyTo(content, 0);

        var file = CreateFile(
            "large.pdf", "application/pdf", content);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.Upload(
                4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(0, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Upload_AcceptsFileAtSizeLimit()
    {
        var content = new byte[5 * 1024 * 1024];

        PdfContent().CopyTo(content, 0);

        var file = CreateFile(
            "boundary.pdf", "application/pdf", content);

        var result = await service.Upload(
            4, 5, AttachmentBookingType.Travel, file);

        Assert.Equal(5242880L, result.SizeBytes);
        Assert.Equal(1, gateway.CreateCalls);

        var (stored, _) = await service.Open(4, 5, AttachmentBookingType.Travel, result.Id);

        Assert.Equal(content, ((MemoryStream)stored).ToArray());
    }

    [Fact]
    public async Task Upload_RejectsIncorrectContentType()
    {
        var file = CreateFile(
            "test.pdf", "image/png", PdfContent());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.Upload(
                4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(0, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Upload_RejectsInvalidSignature()
    {
        var file = CreateFile(
            "fake.pdf",
            "application/pdf",
            "Not a PDF"u8.ToArray());

        var exception =
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.Upload(
                    4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(
            "Invalid file signature.", exception.Message);

        Assert.Equal(0, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Upload_DuplicateOriginalNamesUseUniqueStorageNames()
    {
        var first = await service.Upload(
            4, 5, AttachmentBookingType.Travel,
            CreateFile("ticket.pdf", "application/pdf", PdfContent()));

        var second = await service.Upload(
            4, 5, AttachmentBookingType.Travel,
            CreateFile("ticket.pdf", "application/pdf", PdfContent()));

        Assert.Equal(first.FileName, second.FileName);

        Assert.NotEqual(
            first.StoredFileName, second.StoredFileName);

        Assert.Equal(2, Directory.GetFiles(storagePath).Length);
    }

    [Fact]
    public async Task Upload_WhenAccessDenied_DoesNotStoreFile()
    {
        gateway.AccessError = new RpcException(
            new Status(StatusCode.PermissionDenied, "Access denied"));

        var file = CreateFile(
            "ticket.pdf", "application/pdf", PdfContent());

        var exception = await Assert.ThrowsAsync<RpcException>(() =>
            service.Upload(
                4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(StatusCode.PermissionDenied, exception.StatusCode);
        Assert.Equal(0, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Upload_WhenBookingLimitReached_RemovesStoredFile()
    {
        gateway.CreateError = new RpcException(
            new Status(
                StatusCode.ResourceExhausted,
                "A booking can have a maximum of 10 files."));

        var file = CreateFile(
            "ticket.pdf", "application/pdf", PdfContent());

        var exception = await Assert.ThrowsAsync<RpcException>(() =>
            service.Upload(
                4, 5, AttachmentBookingType.Travel, file));

        Assert.Equal(StatusCode.ResourceExhausted, exception.StatusCode);
        Assert.Equal(1, gateway.CreateCalls);
        AssertNoStoredFiles();
    }

    [Fact]
    public async Task Delete_RemovesPhysicalFile()
    {
        var attachment = await service.Upload(
            4, 5, AttachmentBookingType.Travel,
            CreateFile("ticket.pdf", "application/pdf", PdfContent()));

        string filePath = Path.Combine(
            storagePath, attachment.StoredFileName);

        Assert.True(File.Exists(filePath));

        await service.Delete(
            4, 5, AttachmentBookingType.Travel, attachment.Id);

        Assert.False(File.Exists(filePath));
        Assert.Equal(1, gateway.DeleteCalls);
    }

    public void Dispose()
    {
        if (Directory.Exists(storagePath))
        {
            Directory.Delete(storagePath, recursive: true);
        }
    }

    private sealed class FakeGateway : IFileGateway
    {
        public Exception? AccessError { get; set; }
        public Exception? CreateError { get; set; }

        public int CreateCalls { get; private set; }
        public int DeleteCalls { get; private set; }

        private BookingAttachment? attachment;

        public Task<long> CheckUploadAccess(
            long userId,
            long bookingId,
            AttachmentBookingType bookingType)
        {
            return AccessError is null
                ? Task.FromResult(5L)
                : Task.FromException<long>(AccessError);
        }

        public Task<BookingAttachment> Create(
            long userId,
            long bookingId,
            AttachmentBookingType bookingType,
            StoredFile file)
        {
            CreateCalls++;

            if (CreateError is not null)
            {
                return Task.FromException<BookingAttachment>(
                    CreateError);
            }

            attachment = new BookingAttachment
            {
                Id = CreateCalls,
                BookingId = bookingId,
                BookingType = bookingType,
                FileName = file.FileName,
                StoredFileName = file.StoredFileName,
                ContentType = file.ContentType,
                SizeBytes = file.SizeBytes,
                UploadedBy = userId,
                UploadedAt = DateTime.UtcNow,
                TripId = 5,
                WrappedFileKey = file.WrappedFileKey
            };

            return Task.FromResult(attachment);
        }

        public Task<IReadOnlyList<BookingAttachment>> GetForBooking(
            long userId,
            long bookingId,
            AttachmentBookingType bookingType)
        {
            throw new NotImplementedException();
        }

        public Task<BookingAttachment> GetById(
            long userId,
            long bookingId,
            AttachmentBookingType bookingType,
            long attachmentId)
        {
            return Task.FromResult(attachment!);
        }

        public Task<string> Delete(
            long userId,
            long bookingId,
            AttachmentBookingType bookingType,
            long attachmentId)
        {
            DeleteCalls++;

            return Task.FromResult(
                attachment!.StoredFileName);
        }
    }

    private sealed class FakeTripKeys : ITripKeyService
    {
        private readonly byte[] key = FileCrypto.NewKey();

        public Task<byte[]> GetKey(long userId, long tripId) => Task.FromResult(key);

        public Task ShareWith(long userId, long tripId, IReadOnlyCollection<long> recipientIds) =>
            throw new NotImplementedException();

        public Task<string> WrapForLink(long userId, long tripId, string token) =>
            throw new NotImplementedException();

        public Task<string> WrapForNewMember(long userId, long tripId, string token, string wrappedForLink) =>
            throw new NotImplementedException();
    }

    [Fact]
    public async Task Upload_StoresTheFileEncrypted_AndOpenReturnsTheOriginal()
    {
        var attachment = await service.Upload(
            1, 2, AttachmentBookingType.Stay,
            CreateFile("test.pdf", "application/pdf", PdfContent()));

        var stored = await File.ReadAllBytesAsync(
            Directory.EnumerateFiles(storagePath).Single());
        var (content, _) = await service.Open(1, 2, AttachmentBookingType.Stay, attachment.Id);
        using var opened = new MemoryStream();
        await content.CopyToAsync(opened);

        Assert.Equal(-1, stored.AsSpan().IndexOf("%PDF"u8));
        Assert.Equal(PdfContent(), opened.ToArray());
        Assert.Equal(PdfContent().Length, attachment.SizeBytes);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "WebApi.Tests";
        public string EnvironmentName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public string WebRootPath { get; set; } = Path.GetTempPath();

        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();

        public IFileProvider WebRootFileProvider { get; set; } =
            new NullFileProvider();
    }
}
