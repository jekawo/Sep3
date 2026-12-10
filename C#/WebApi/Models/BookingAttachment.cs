namespace WebApi.Models;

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
}