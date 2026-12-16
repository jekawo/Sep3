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
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Components.Shared;

public partial class ChangePasswordDialog : ComponentBase
{
    public ChangePasswordDialog(IAccountService accountService)
    {
        AccountService = accountService;
    }

    private readonly IAccountService AccountService;

    /// <summary>true = the dialog is open.</summary>
    [Parameter] public bool Show { get; set; }

    /// <summary>Cancel, a click on the dim area or Escape. The page closes the dialog.</summary>
    [Parameter] public EventCallback OnCancel { get; set; }

    /// <summary>The password was changed. The page closes the dialog.</summary>
    [Parameter] public EventCallback OnSaved { get; set; }

    private ChangePasswordFormModel model = new();
    private bool saving;
    private string? error;

    private async Task SaveAsync()
    {
        saving = true;
        error = null;

        try
        {
            await AccountService.UpdateAsync(new UpdateUserRequest
            {
                PreviousPassword = model.CurrentPassword,
                Password = model.NewPassword
            });

            Reset();
            await OnSaved.InvokeAsync();
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            error = "Your current password is wrong.";
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            error = "The new password does not meet the rules above.";
        }
        catch (Exception)
        {
            error = "We couldn't change your password. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    private async Task CancelAsync()
    {
        if (saving)
            return;

        Reset();
        await OnCancel.InvokeAsync();
    }

    // Passwords should not stay in memory or reappear the next time the dialog opens.
    private void Reset()
    {
        model = new ChangePasswordFormModel();
        error = null;
    }
}
