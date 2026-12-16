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

namespace Tagalong.Client.Components.Pages;

public partial class Login : ComponentBase
{
    public Login(IAuthService authService, TokenStore tokenStore, NavigationManager nav)
    {
        AuthService = authService;
        TokenStore = tokenStore;
        Nav = nav;
    }

    private readonly IAuthService AuthService;
    private readonly TokenStore TokenStore;
    private readonly NavigationManager Nav;

    [Parameter, SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    // Set by the register page, so the user can see that signing up worked.
    [Parameter, SupplyParameterFromQuery]
    public bool Registered { get; set; }

    private LoginFormModel model = new();

    private bool loading = false;
    private string? error;
    private LoginResponse? pendingLogin;
    private string? recoveryCode;


    private async Task LoginAsync()
    {
        if (loading)
            return;

        loading = true;
        error = null;

        try
        {
            LoginResponse login = await AuthService.LoginAsync(
                model.Username,
                model.Password);

            if (login.Expiry <= DateTime.UtcNow)
            {
                error = "The login token has expired.";
                return;
            }

            model.Password = string.Empty;

            // The first login since recovery codes: show the code before going on.
            if (login.RecoveryCode is not null)
            {
                pendingLogin = login;
                recoveryCode = login.RecoveryCode;
                return;
            }

            pendingLogin = login;
            await FinishLoginAsync();
            pendingLogin = null;
        }
        catch (HttpRequestException e)
            when(e.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            error = "Incorrect username or password.";
        }
        catch (HttpRequestException e)
            when (e.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            error = "Please check your login details.";
        }
        catch (Exception)
        {
            error = "Unable to log in. Please try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private async Task FinishLoginAsync()
    {
        await TokenStore.SetTokensAsync(pendingLogin!);

        if (!string.IsNullOrWhiteSpace(InviteCode))
        {
            Nav.NavigateTo(
                $"/invite/{Uri.EscapeDataString(InviteCode)}");
        }
        else
        {
            Nav.NavigateTo(IsLocal(ReturnUrl) ? ReturnUrl! : "/trips", replace: true);
        }
    }

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url)
        && url.StartsWith('/')
        && !url.StartsWith("//")
        && !url.StartsWith("/\\");

    [SupplyParameterFromQuery(Name = "invite")]
    public string? InviteCode { get; set; }

    private string RegisterUrl =>
        string.IsNullOrWhiteSpace(InviteCode)
            ? "/register"
            : $"/register?invite={Uri.EscapeDataString(InviteCode)}";
}
