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
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

public partial class Register : ComponentBase
{
    public Register(IAuthService authService, NavigationManager nav)
    {
        AuthService = authService;
        Nav = nav;
    }

    private readonly IAuthService AuthService;
    private readonly NavigationManager Nav;

    private RegisterFormModel model = new();

    private bool loading = false;
    private string? error;
    private string? recoveryCode;

    private async Task RegisterAsync()
    {
        if (loading)
            return;

        loading = true;
        error = null;

        try
        {
            recoveryCode = await AuthService.RegisterAsync(
                model.Name,
                model.Username,
                model.Email,
                model.Password);
        }
        catch (HttpRequestException e)
            when (e.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            error = "That username or email is already in use.";
        }
        catch (HttpRequestException e)
            when (e.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            error = "Please check your registration details.";
        }
        catch (Exception)
        {
            error = "Unable to create account. Please try again.";
        }
        finally
        {
            loading = false;
        }

        if (error is null)
        {
            model.Password = string.Empty;
            model.RepeatPassword = string.Empty;
        }
    }
    
    [SupplyParameterFromQuery(Name = "invite")]
    public string? InviteCode { get; set; }

    // The login page shows that the account was created.
    private string LoginAfterSignupUrl =>
        string.IsNullOrWhiteSpace(InviteCode)
            ? "/login?registered=true"
            : $"/login?invite={Uri.EscapeDataString(InviteCode)}&registered=true";

    private string LoginUrl =>
        string.IsNullOrWhiteSpace(InviteCode)
            ? "/login"
            : $"/login?invite={Uri.EscapeDataString(InviteCode)}";
}
