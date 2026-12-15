namespace Tagalong.Contracts.DTOs;

/// <summary>
/// Represents public attachment metadata shared
/// between the Web API and the client.
/// </summary>
public class BookingAttachmentDto
{
    public long Id { get; set; }
    public long BookingId { get; set; }
    public string BookingType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public long UploadedBy { get; set; }
    public string UploaderName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public string Url { get; set; } = string.Empty;
}