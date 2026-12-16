using System.ComponentModel.DataAnnotations;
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

public partial class Recover : ComponentBase
{
    public Recover(IAuthService authService, NavigationManager nav)
    {
        AuthService = authService;
        Nav = nav;
    }

    private readonly IAuthService AuthService;
    private readonly NavigationManager Nav;

    private readonly Model model = new();

    private bool saving;
    private string? error;
    private string? newCode;

    private sealed class Model
    {
        [Required(ErrorMessage = "Enter your username or email.")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your recovery code.")]
        public string RecoveryCode { get; set; } = string.Empty;

        // The same rule as the WebApi and the sign-up form.
        [Required(ErrorMessage = "Enter a new password.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\w\s]).+$",
            ErrorMessage = "Password must contain uppercase, lowercase, a number and a symbol.")]
        public string NewPassword { get; set; } = string.Empty;
    }

    private async Task SubmitAsync()
    {
        saving = true;
        error = null;

        try
        {
            newCode = await AuthService.RecoverAsync(model.UsernameOrEmail, model.RecoveryCode, model.NewPassword);
            model.NewPassword = string.Empty;
            model.RecoveryCode = string.Empty;
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            error = "That username and recovery code do not match.";
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            error = "Too many attempts. Wait a minute and try again.";
        }
        catch (Exception)
        {
            error = "We couldn't reset your password. Try again.";
        }
        finally
        {
            saving = false;
        }
    }
}
