using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class FilePicker : ComponentBase
{
    public FilePicker(IFileClientService fileService, IJSRuntime jS)
    {
        FileService = fileService;
        JS = jS;
    }

    private readonly IFileClientService FileService;
    private readonly IJSRuntime JS;

    /// <summary>Files already saved (e.g. on Edit travel). Empty on Add.</summary>
    [Parameter] public List<BookingAttachmentDto> ExistingFiles { get; set; } = new();

    /// <summary>Called when "Remove" is clicked on a saved file. The page decides when it is really removed.</summary>
    [Parameter] public EventCallback<BookingAttachmentDto> OnRemoveExistingFile { get; set; }

    /// <summary>Picked files are added to this list. The page owns it and uploads them when saving.</summary>
    [Parameter, EditorRequired] public List<PendingFile> PendingFiles { get; set; } = new();

    /// <summary>The small grey line in the dashed box.</summary>
    [Parameter]
    public string Hint { get; set; } =
        "PDF, PNG or JPEG · Max 5 MB per file · Up to 10 files";

    [Parameter]
    public bool Busy { get; set; }

    private const string Accept = ".pdf,.png,.jpg,.jpeg";    
    private const long MaxFileSize = 5 * 1024 * 1024;   // 5 MB
    private const int MaxFileCount = 10;

    private string? fileError;

    private bool HasFiles => ExistingFiles.Count > 0 || PendingFiles.Count > 0;

    // Validates selected files before adding them to the upload queue.
private async Task PickFilesAsync(InputFileChangeEventArgs e)
{
    if (Busy)
        return;
    
    fileError = null;

    int remainingSlots = MaxFileCount
                         - ExistingFiles.Count
                         - PendingFiles.Count;

    if (e.FileCount > remainingSlots)
    {
        fileError = "A booking can have a maximum of 10 files.";
        return;
    }

    foreach (var file in e.GetMultipleFiles(MaxFileCount))
    {
        string extension = Path.GetExtension(file.Name)
            .ToLowerInvariant();

        string? expectedContentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => null
        };

        if (expectedContentType is null)
        {
            fileError = $"{file.Name} is not a PDF, PNG or JPEG file.";
            continue;
        }

        if (file.ContentType != expectedContentType
            && file.ContentType != "application/octet-stream"
            && !string.IsNullOrEmpty(file.ContentType))
        {
            fileError = $"{file.Name} has an invalid content type.";
            continue;
        }

        if (file.Size == 0)
        {
            fileError = $"{file.Name} is empty.";
            continue;
        }

        if (file.Size > MaxFileSize)
        {
            fileError = $"{file.Name} exceeds the 5 MB limit.";
            continue;
        }

        try
        {
            await using var stream =
                file.OpenReadStream(MaxFileSize);

            using var memory = new MemoryStream();

            await stream.CopyToAsync(memory);

            PendingFiles.Add(new PendingFile
            {
                Name = file.Name,
                ContentType = expectedContentType,
                Content = memory.ToArray()
            });
        }
        catch (Exception)
        {
            fileError = $"We couldn't read {file.Name}. Try again.";
        } 
    } 
}
private bool openingFile;

// Retrieves an authorized attachment and passes it to the browser.
    private async Task OpenFileAsync(BookingAttachmentDto file)
    {
        if (Busy || openingFile)
            return;

        openingFile = true;
        fileError = null;

        try
        {
            await AttachmentDownloadHelper.DownloadAsync(
                FileService, JS, file);
        }
        catch (Exception)
        {
            fileError = "We couldn't open the attachment. Try again.";
        }
        finally
        {
            openingFile = false;
        }
    }
}
