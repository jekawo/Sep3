namespace WebApi.Models;

/// <summary>A file that has been written to disk, ready to be recorded in the data server.</summary>
public class StoredFile
{
    public string FileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    /// <summary>The size of the file itself. The encrypted file on disk is slightly larger.</summary>
    public long SizeBytes { get; set; }

    /// <summary>The file's key, encrypted with the trip key.</summary>
    public string WrappedFileKey { get; set; } = string.Empty;
}