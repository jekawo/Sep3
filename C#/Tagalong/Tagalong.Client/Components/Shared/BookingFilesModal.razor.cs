using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class BookingFilesModal : ComponentBase
{
    public BookingFilesModal(IFileClientService fileService, IJSRuntime jS)
    {
        FileService = fileService;
        JS = jS;
    }

    private readonly IFileClientService FileService;
    private readonly IJSRuntime JS;

    [Parameter] public bool Show { get; set; }

    [Parameter] public bool Loading { get; set; }

    [Parameter] public string? Error { get; set; }

    [Parameter]
    public List<BookingAttachmentDto> Files { get; set; } = new();

    [Parameter] public EventCallback OnClose { get; set; }

    private bool openingFile;
    private string? openError;

    private async Task OpenFileAsync(BookingAttachmentDto file)
    {
        if (openingFile)
            return;

        openingFile = true;
        openError = null;

        try
        {
            await AttachmentDownloadHelper.DownloadAsync(
                FileService, JS, file);
        }
        catch (Exception)
        {
            openError = "We couldn't open the attachment. Try again.";
        }
        finally
        {
            openingFile = false;
        }
    }
}
