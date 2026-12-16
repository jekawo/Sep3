using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

public partial class FilePickerExamples : ComponentBase
{
    private readonly List<PendingFile> emptyPending = new();
    private readonly List<PendingFile> editPending = new();

    private readonly List<BookingAttachmentDto> existing = new()
    {
        new BookingAttachmentDto { Id = 1, FileName = "dsb-ticket.pdf", ContentType = "application/pdf",
                            SizeBytes = 240 * 1024, Url = "#" }
    };
}
