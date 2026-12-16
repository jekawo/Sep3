using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Pages;

public partial class Account : ComponentBase
{
    public Account(IAccountService accountService, TokenStore tokenStore, NavigationManager nav)
    {
        AccountService = accountService;
        TokenStore = tokenStore;
        Nav = nav;
    }

    private readonly IAccountService AccountService;
    private readonly TokenStore TokenStore;
    private readonly NavigationManager Nav;

    private UserResponse? user;
    private AccountFormModel form = new();
    private ConfirmModel confirm = new();

    private bool loading = true;
    private bool saving;
    private bool showConfirm;
    private bool showChangePassword;
    private bool showRecoveryCode;

    private ConfirmModel deleteConfirm = new();
    private bool showDelete;
    private bool deleting;
    private string? deleteError;

    private string? loadError;
    private string? confirmError;
    private string? message;
    private bool messageIsError;

    // Users created before names existed fall back to their username.
    private string DisplayName => string.IsNullOrWhiteSpace(user?.Name) ? user?.Username ?? "" : user.Name;

    private sealed class ConfirmModel
    {
        public string Password { get; set; } = string.Empty;
    }

    protected override async Task OnInitializedAsync()
    {
        if (TokenStore.Tokens is null)
        {
            loadError = "Log in to see your account.";
            loading = false;
            return;
        }

        try
        {
            user = await AccountService.GetMeAsync();
            FillForm();
        }
        catch (Exception)
        {
            loadError = "We couldn't load your account. Log in again and try once more.";
        }
        finally
        {
            loading = false;
        }
    }

    private void FillForm() => form = new AccountFormModel
    {
        Name = user!.Name ?? "",
        Username = user.Username,
        Email = user.Email
    };

    private UpdateUserRequest ChangedFields() => new()
    {
        // Unchanged fields stay null, so the WebApi leaves them alone.
        Name = form.Name.Trim() == (user!.Name ?? "") ? null : form.Name.Trim(),
        Username = form.Username.Trim() == user.Username ? null : form.Username.Trim(),
        Email = string.Equals(form.Email.Trim(), user.Email, StringComparison.OrdinalIgnoreCase) ? null : form.Email.Trim()
    };

    private void AskForPassword()
    {
        message = null;

        var changes = ChangedFields();
        if (changes.Name is null && changes.Username is null && changes.Email is null)
        {
            ShowMessage("There are no changes to save.", isError: false);
            return;
        }

        confirm = new ConfirmModel();
        confirmError = null;
        showConfirm = true;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrEmpty(confirm.Password))
        {
            confirmError = "Enter your password.";
            return;
        }

        saving = true;
        confirmError = null;

        var changes = ChangedFields();
        changes.PreviousPassword = confirm.Password;

        try
        {
            await AccountService.UpdateAsync(changes);

            user = await AccountService.GetMeAsync();
            FillForm();
            showConfirm = false;
            confirm = new ConfirmModel();
            ShowMessage("Your details are saved.", isError: false);
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            confirmError = "That password is wrong.";
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            showConfirm = false;
            ShowMessage("That username or email is already in use.", isError: true);
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            showConfirm = false;
            ShowMessage("Please check your details.", isError: true);
        }
        catch (Exception)
        {
            confirmError = "We couldn't save your changes. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    private void CloseConfirm()
    {
        if (saving)
            return;

        showConfirm = false;
        confirm = new ConfirmModel();
    }

    private void PasswordChanged()
    {
        showChangePassword = false;
        ShowMessage("Your password is changed.", isError: false);
    }

    private void ShowMessage(string text, bool isError)
    {
        message = text;
        messageIsError = isError;
    }

    private async Task LogOutAsync()
    {
        await TokenStore.LogoutAsync();
        Nav.NavigateTo("/login");
    }

    private void AskToDelete()
    {
        deleteConfirm = new ConfirmModel();
        deleteError = null;
        showDelete = true;
    }

    private async Task DeleteAsync()
    {
        if (string.IsNullOrEmpty(deleteConfirm.Password))
        {
            deleteError = "Enter your password.";
            return;
        }

        deleting = true;
        deleteError = null;

        try
        {
            await AccountService.DeleteAsync(deleteConfirm.Password);

            // The server already ended every session, so only this device's tokens are left to clear.
            await TokenStore.ClearTokensAsync();
            Nav.NavigateTo("/login");
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            deleteError = "That password is wrong.";
        }
        catch (Exception)
        {
            deleteError = "We couldn't delete your account. Try again.";
        }
        finally
        {
            deleting = false;
        }
    }

    private void CloseDelete()
    {
        if (deleting)
            return;

        showDelete = false;
        deleteConfirm = new ConfirmModel();
    }
}
