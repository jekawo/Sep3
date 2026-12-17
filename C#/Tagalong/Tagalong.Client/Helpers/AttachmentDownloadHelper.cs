using Microsoft.JSInterop;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Helpers;

/// <summary>
/// Downloads booking attachments through the authenticated API.
/// </summary>
public static class AttachmentDownloadHelper
{
    /// <summary>Fetches a file through the API and hands it to the browser to open.</summary>
    public static async Task DownloadAsync(
        IFileClientService fileService,
        IJSRuntime js,
        BookingAttachmentDto file)
    {
        byte[] content = await fileService.OpenAsync(
            file.BookingType,
            file.BookingId,
            file.Id);

        await js.InvokeVoidAsync(
            "attachmentFiles.open",
            file.FileName,
            file.ContentType,
            content);
    }
}