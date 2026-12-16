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
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class ConfirmDialog : ComponentBase
{
    /// <summary>true = the dialog is open.</summary>
    [Parameter] public bool Show { get; set; }

    /// <summary>e.g. "Delete expense?"</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>e.g. "This can't be undone."</summary>
    [Parameter, EditorRequired] public string Body { get; set; } = "";

    [Parameter] public string ConfirmText { get; set; } = "Delete";

    [Parameter] public string CancelText { get; set; } = "Cancel";

    /// <summary>true = the confirm button uses the danger colour.</summary>
    [Parameter] public bool Danger { get; set; } = true;

    /// <summary>Called when the confirm button is clicked. The page does the action and closes the dialog.</summary>
    [Parameter] public EventCallback OnConfirm { get; set; }

    /// <summary>Called on Cancel, a click on the dim area, or Escape. The page closes the dialog.</summary>
    [Parameter] public EventCallback OnCancel { get; set; }
}
