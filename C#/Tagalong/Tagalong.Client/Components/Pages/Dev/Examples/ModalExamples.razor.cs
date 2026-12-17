using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

/// <summary>Component gallery examples for Modal.</summary>
public partial class ModalExamples : ComponentBase
{
    private bool showModal;
    private bool showNarrow;
    private bool showDelete;
    private bool showLeave;
    private string? lastResult;
    private string contactName = "";

    private void CloseModal()
    {
        showModal = false;
        lastResult = "Modal closed";
    }

    private void SaveContact()
    {
        showModal = false;
        lastResult = $"Saved contact \"{contactName}\"";
        contactName = "";
    }

    private void CloseNarrow()
    {
        showNarrow = false;
        lastResult = "Narrow modal closed";
    }

    private void ConfirmDelete()
    {
        showDelete = false;
        lastResult = "Deleted (confirmed)";
    }

    private void CancelDelete()
    {
        showDelete = false;
        lastResult = "Delete cancelled";
    }

    private void ConfirmLeave()
    {
        showLeave = false;
        lastResult = "Left trip (confirmed)";
    }

    private void CancelLeave()
    {
        showLeave = false;
        lastResult = "Stayed (cancelled)";
    }
}
