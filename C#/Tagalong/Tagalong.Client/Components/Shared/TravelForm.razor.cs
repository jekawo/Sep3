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

namespace Tagalong.Client.Components.Shared;

public partial class TravelForm : ComponentBase
{
    [Parameter, EditorRequired] public TravelFormModel Model { get; set; } = new();

    /// <summary>The trip's participants – the rows in "Who's travelling".</summary>
    [Parameter, EditorRequired] public List<UserSummaryDto> Members { get; set; } = new();

    [Parameter, EditorRequired] public int CurrentUserId { get; set; }

    /// <summary>Files already saved on the booking (only on Edit travel).</summary>
    [Parameter]
    public List<BookingAttachmentDto> ExistingFiles { get; set; } = new();

    /// <summary>Called when "Remove" is clicked on a saved file. The page removes it when saving.</summary>
    [Parameter]
    public EventCallback<BookingAttachmentDto> OnRemoveExistingFile { get; set; }
    
    /// <summary>Files picked here; the page uploads them after saving. The page owns the list.</summary>
    [Parameter, EditorRequired] public List<PendingFile> PendingFiles { get; set; } = new();

    [Parameter, EditorRequired] public string SubmitText { get; set; } = "";
    [Parameter] public string BusyText { get; set; } = "Saving…";

    /// <summary>true while saving or deleting – disables the submit button.</summary>
    [Parameter] public bool Busy { get; set; }

    /// <summary>Shown above the submit button, e.g. "We couldn't save. Try again."</summary>
    [Parameter] public string? Error { get; set; }

    [Parameter] public EventCallback OnValidSubmit { get; set; }

    /// <summary>Shown under the submit button, e.g. "Delete travel".</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // ---- This is a ----

    // SegmentedControl works with 0 (left) and 1 (right), the model with TravelKind.
    private int KindIndex
    {
        get => Model.Kind == TravelKind.Booking ? 0 : 1;
        set => Model.Kind = value == 0 ? TravelKind.Booking : TravelKind.Agreement;
    }

    // ---- Who's travelling ----

    private bool AllChecked => Members.Count > 0 && Model.TravellerIds.Count == Members.Count;

    private void SetTraveller(int userId, bool isChecked)
    {
        if (isChecked && !Model.TravellerIds.Contains(userId))
            Model.TravellerIds.Add(userId);
        else if (!isChecked)
            Model.TravellerIds.Remove(userId);
    }

    private void ToggleAll()
    {
        Model.TravellerIds = AllChecked
            ? new List<int>()
            : Members.Select(m => m.Id).ToList();
    }
}
