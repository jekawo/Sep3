namespace WebApi.Models;

/// <summary>
/// Represents attachment metadata retrieved from the database,
/// including its booking relation and internal storage reference.
/// </summary>
public class BookingAttachment
{
    public long Id { get; set; }

    public long BookingId { get; set; }

    public AttachmentBookingType BookingType { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public long UploadedBy { get; set; }

    public string UploaderName { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }

    public long TripId { get; set; }

    public string WrappedFileKey { get; set; } = string.Empty;
}