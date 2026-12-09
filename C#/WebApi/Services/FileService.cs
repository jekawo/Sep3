using WebApi.Models;
using WebApi.Services.Interfaces;

namespace WebApi.Services;

public class FileService(
    IConfiguration configuration,
    IWebHostEnvironment environment) : IFileService
{
    //File validation 
    private const long MaxFileSize = 5 * 1024 * 1024;

    private static readonly string[] AllowedExtensions =
    {
        ".pdf",
        ".png"
    };
    
    //MIME types vi acceptere
    private static readonly Dictionary<string, string>
        AllowedContentTypes = new()
        {
            { ".pdf", "application/pdf" },
            { ".png", "image/png" }
        };
    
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
            }
        };
    
    public async Task<StoredFile> Upload(IFormFile file)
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
                "Only PDF and PNG files are allowed.");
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

            await file.CopyToAsync(stream); //kopiere filen ind til vores filsystem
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
            SizeBytes = file.Length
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
}
