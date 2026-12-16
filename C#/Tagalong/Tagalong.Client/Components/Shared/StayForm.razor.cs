using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Components.Shared;

public partial class StayForm : ComponentBase
{
    [Parameter, EditorRequired]
    public CreateStayBookingRequest Model { get; set; } = new();

    [Parameter, EditorRequired]
    public List<UserSummaryDto> Members { get; set; } = new();

    [Parameter, EditorRequired]
    public int CurrentUserId { get; set; }

    [Parameter, EditorRequired]
    public string SubmitText { get; set; } = "";

    [Parameter]
    public string BusyText { get; set; } = "Saving…";

    [Parameter]
    public bool Busy { get; set; }

    [Parameter]
    public string? Error { get; set; }

    [Parameter]
    public EventCallback OnValidSubmit { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
    
    /// <summary>Attachments already saved on the booking.</summary>
    [Parameter]
    public List<BookingAttachmentDto> ExistingFiles { get; set; } = new();

    /// <summary>Files selected for upload when saving.</summary>
    [Parameter]
    public List<PendingFile> PendingFiles { get; set; } = new();

    /// <summary>Marks an existing attachment for removal.</summary>
    [Parameter]
    public EventCallback<BookingAttachmentDto> OnRemoveExistingFile { get; set; }

    private bool AllChecked =>
        Members.Count > 0 &&
        Members.All(member => Model.GuestIds.Contains(member.Id));

    private void SetGuest(long userId, bool isChecked)
    {
        if (isChecked && !Model.GuestIds.Contains(userId))
            Model.GuestIds.Add(userId);
        else if (!isChecked)
            Model.GuestIds.Remove(userId);
    }

    private void ToggleAll()
    {
        Model.GuestIds = AllChecked
            ? new List<long>()
            : Members.Select(member => (long)member.Id).ToList();
    }
}
