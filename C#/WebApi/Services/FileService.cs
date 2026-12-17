using System.Security.Cryptography;
using WebApi.Helpers;
using WebApi.Models;
using WebApi.Services.Interfaces;
using Grpc.Core;
using WebApi.Gateways.Interfaces;

namespace WebApi.Services;

/// <summary>Stores booking attachments encrypted on disk and their metadata in the data server.</summary>
public class FileService(
    IConfiguration configuration,
    IWebHostEnvironment environment,
    IFileGateway fileGateway, 
    ITripKeyService tripKeys,
    ILogger<FileService> logger) : IFileService
{
    //File validation 
    private const long MaxFileSize = 5 * 1024 * 1024;

    private static readonly string[] AllowedExtensions =
    {
        ".pdf",
        ".png",
        ".jpg",
        ".jpeg"
    };
    
    // Supported file extensions and their corresponding MIME types.
    private static readonly Dictionary<string, string>
        AllowedContentTypes = new()
        {
            { ".pdf", "application/pdf" },
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" }
        };
    
    // Expected binary signatures for supported file formats.
    private static readonly Dictionary<string, byte[]>
        FileSignatures = new()
        {
            {
                ".pdf",
                new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }
            },
            {
                ".png",
                new byte[]
                {
                    0x89, 0x50, 0x4E, 0x47,
                    0x0D, 0x0A, 0x1A, 0x0A
                }
            },
            {
                ".jpg",
                new byte[] { 0xFF, 0xD8, 0xFF }
            },
            {
                ".jpeg",
                new byte[] { 0xFF, 0xD8, 0xFF }
            }
        };
    
    /// <inheritdoc />
    public async Task<BookingAttachment> Upload(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType,
        IFormFile file)
    {
        // Verify that the user is allowed to modify the booking.
        long tripId = await fileGateway.CheckUploadAccess(
            userId, bookingId, bookingType);

        byte[] tripKey = await tripKeys.GetKey(userId, tripId);

        // Validate, encrypt and store the physical file.
        StoredFile storedFile = await SaveFile(file, tripKey);

        try
        {
            // Persist attachment metadata in the database.
            return await fileGateway.Create(
                userId,
                bookingId,
                bookingType,
                storedFile);
        }
        catch (RpcException ex) when (
            ex.StatusCode == StatusCode.InvalidArgument ||
            ex.StatusCode == StatusCode.PermissionDenied ||
            (ex.StatusCode == StatusCode.ResourceExhausted &&
             ex.Status.Detail ==
             "A booking can have a maximum of 10 files."))
        {
            // Remove the physical file when metadata creation is rejected.
            DeleteStoredFile(storedFile.StoredFileName);

            throw;
        }
        catch (Exception ex)
        {
            // Preserve the file if the database outcome is uncertain.
            logger.LogError(ex,
                "Attachment metadata creation failed for {StoredFileName}.",
                storedFile.StoredFileName);

            throw;
        }
    }
    
    private async Task<StoredFile> SaveFile(IFormFile file, byte[] tripKey)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException(
                "No file uploaded.");
        }

        if (file.Length > MaxFileSize)
        {
            throw new ArgumentException(
                "File size cannot exceed 5 MB.");
        }

        string extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension)) // Hvis filendelsen ikke findes i arrayet, skal filen afvises.
        {
            throw new ArgumentException(
                "Only PDF, PNG and JPEG files are allowed.");
        }

        if (file.ContentType != AllowedContentTypes[extension]
            && file.ContentType != "application/octet-stream")
        {
            throw new ArgumentException(
                "Invalid content type.");
        }

        if (!await HasValidSignatureAsync(file, extension))
        {
            throw new ArgumentException(
                "Invalid file signature.");
        }

        string storagePath = configuration["FileStorage:Path"]
                             ?? throw new InvalidOperationException(
                                 "File storage path is not configured.");

        string uploadFolder = Path.GetFullPath(
            storagePath,
            environment.ContentRootPath
        );
        
        Directory.CreateDirectory(uploadFolder);
        
        //Guid bruges til:
        //Hvis vi gemmer begge under det oprindelige navn,
        //risikerer vi at overskrive den første fil.
        string uniqueFileName = 
            Guid.NewGuid().ToString() + extension; 
        
        string filePath = Path.Combine(
            uploadFolder,
            uniqueFileName
        );
        
        // Every file has its own key, stored encrypted with the trip key.
        byte[] fileKey = FileCrypto.NewKey();

        using var content = new MemoryStream();
        await file.CopyToAsync(content);

        byte[] encrypted = FileCrypto.EncryptFile(fileKey, content.ToArray(), uniqueFileName);

        //Gem selve filen
        bool fileCreated = false;

        try
        {
            //Giver adgang yil at skrive en fil på disk
            await using var stream = new FileStream( 
                filePath,
                FileMode.CreateNew //Opretter en ny fil uden at overskrive en eksisterende
            );

            fileCreated = true;

            await stream.WriteAsync(encrypted); // Kun den krypterede fil gemmes på disken
        }
        catch
        {
            if (fileCreated && File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            throw;
        }

        return new StoredFile
        {
            FileName = Path.GetFileName(file.FileName),
            StoredFileName = uniqueFileName,
            ContentType = AllowedContentTypes[extension],
            SizeBytes = file.Length,
            WrappedFileKey = Convert.ToBase64String(
                FileCrypto.Seal(tripKey, fileKey, FileKeyContext(uniqueFileName)))
        };
    }

private static async Task<bool> HasValidSignatureAsync(
    IFormFile file,
    string extension)
{
    byte[] expectedSignature = FileSignatures[extension];

    if (file.Length < expectedSignature.Length)
    {
        return false;
    }

    byte[] header = new byte[expectedSignature.Length];

    await using var stream = file.OpenReadStream();

    await stream.ReadExactlyAsync(header);

    return header.SequenceEqual(expectedSignature);
}

private void DeleteStoredFile(string storedFileName)
{
    try
    {
        // Ensure the storage reference cannot point outside the storage folder.
        if (storedFileName != Path.GetFileName(storedFileName)
            || !Guid.TryParseExact(
                Path.GetFileNameWithoutExtension(storedFileName),
                "D",
                out _)
            || !AllowedExtensions.Contains(
                Path.GetExtension(storedFileName)))
        {
            throw new InvalidOperationException(
                "Invalid stored file name.");
        }
        
        string storagePath = configuration["FileStorage:Path"]
                             ?? throw new InvalidOperationException(
                                 "File storage path is not configured.");

        string uploadFolder = Path.GetFullPath(
            storagePath,
            environment.ContentRootPath);

        string filePath = Path.Combine(
            uploadFolder,
            storedFileName);

        File.Delete(filePath);
    }
    catch (Exception ex)
    {
        logger.LogError(ex,
            "Failed to clean up stored file {StoredFileName}.",
            storedFileName);
    }
}


// Retrieves attachment metadata for an authorized user.
public async Task<IReadOnlyList<BookingAttachment>> GetForBooking(
    long userId,
    long bookingId,
    AttachmentBookingType bookingType)
{
    return await fileGateway.GetForBooking(
        userId, bookingId, bookingType);
}

// Opens a stored file after verifying attachment access.
public async Task<(Stream Content, BookingAttachment Attachment)> Open(
    long userId,
    long bookingId,
    AttachmentBookingType bookingType,
    long attachmentId)
{
    var attachment = await fileGateway.GetById(
        userId,
        bookingId,
        bookingType,
        attachmentId);

    string storedFileName = attachment.StoredFileName;

    string extension = Path.GetExtension(storedFileName);

    if (!AllowedContentTypes.TryGetValue(
            extension, out var expectedContentType)
        || expectedContentType != attachment.ContentType)
    {
        throw new InvalidOperationException(
            "Invalid stored content type.");
    }

    // Prevent invalid storage references and path traversal.
    if (!storedFileName.EndsWith(extension, StringComparison.Ordinal)
        || !Guid.TryParseExact(
            Path.GetFileNameWithoutExtension(storedFileName),
            "D",
            out _)
        || storedFileName != Path.GetFileName(storedFileName))
    {
        throw new InvalidOperationException(
            "Invalid stored file name.");
    }

    string storagePath = configuration["FileStorage:Path"]
                         ?? throw new InvalidOperationException(
                             "File storage path is not configured.");

    string uploadFolder = Path.GetFullPath(
        storagePath,
        environment.ContentRootPath);

    string filePath = Path.Combine(
        uploadFolder,
        storedFileName);

    byte[] encrypted = await File.ReadAllBytesAsync(filePath);
    byte[] tripKey = await tripKeys.GetKey(userId, attachment.TripId);

    try
    {
        byte[] fileKey = FileCrypto.Open(tripKey,
            Convert.FromBase64String(attachment.WrappedFileKey), FileKeyContext(storedFileName));

        byte[] content = FileCrypto.DecryptFile(fileKey, encrypted, storedFileName);

        return (new MemoryStream(content, writable: false), attachment);
    }
    catch (CryptographicException ex)
    {
        logger.LogError(ex, "Could not decrypt {StoredFileName}.", storedFileName);

        throw;
    }
}

private static string FileKeyContext(string storedFileName) => $"file-key|{storedFileName}";

// Removes attachment metadata before deleting the physical file.
public async Task Delete(
    long userId,
    long bookingId,
    AttachmentBookingType bookingType,
    long attachmentId)
{
    string storedFileName = await fileGateway.Delete(
        userId,
        bookingId,
        bookingType,
        attachmentId);

    DeleteStoredFile(storedFileName);
}

/// <inheritdoc />
public async Task<IReadOnlyList<string>> GetStoredFileNames(
    long userId,
    long bookingId,
    AttachmentBookingType bookingType)
{
    try
    {
        var attachments = await fileGateway.GetForBooking(userId, bookingId, bookingType);

        return attachments.Select(attachment => attachment.StoredFileName).ToList();
    }
    catch (RpcException ex)
    {
        // Leftover files are unreadable without the database rows, so deleting the booking goes on.
        logger.LogWarning(ex, "Could not list the files of booking {BookingId}.", bookingId);

        return [];
    }
}

/// <inheritdoc />
public void DeleteStoredFiles(IEnumerable<string> storedFileNames)
{
    foreach (string storedFileName in storedFileNames)
    {
        DeleteStoredFile(storedFileName);
    }
}
}
