using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Shared;

/// <summary>Asks the user to confirm an action.</summary>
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
