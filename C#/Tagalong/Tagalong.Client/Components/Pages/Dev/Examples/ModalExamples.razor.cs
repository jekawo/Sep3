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
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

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
