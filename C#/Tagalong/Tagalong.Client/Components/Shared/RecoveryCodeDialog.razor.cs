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
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class RecoveryCodeDialog : ComponentBase
{
    public RecoveryCodeDialog(IAccountService accountService)
    {
        AccountService = accountService;
    }

    private readonly IAccountService AccountService;

    [Parameter] public bool Show { get; set; }

    [Parameter] public EventCallback OnClose { get; set; }

    private string password = string.Empty;
    private string? newCode;
    private string? error;
    private bool saving;

    private async Task CreateAsync()
    {
        if (string.IsNullOrEmpty(password))
        {
            error = "Enter your password.";
            return;
        }

        saving = true;
        error = null;

        try
        {
            newCode = await AccountService.NewRecoveryCodeAsync(password);
            password = string.Empty;
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            error = "That password is wrong.";
        }
        catch (Exception)
        {
            error = "We couldn't create a code. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    // Neither the password nor the code should be there the next time the dialog opens.
    private async Task CloseAsync()
    {
        if (saving)
            return;

        password = string.Empty;
        newCode = null;
        error = null;
        await OnClose.InvokeAsync();
    }
}
