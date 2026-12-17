using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Components.Pages;

/// <summary>The page an invite link opens: join the trip, or log in first.</summary>
public partial class InviteLanding : ComponentBase
{
    public InviteLanding(IInviteService inviteService, TokenStore tokenStore, NavigationManager nav)
    {
        InviteService = inviteService;
        TokenStore = tokenStore;
        Nav = nav;
    }

    private readonly IInviteService InviteService;
    private readonly TokenStore TokenStore;
    private readonly NavigationManager Nav;

    [Parameter]
    public string Code { get; set; } = string.Empty;

    private bool loading;
    private string? error;

    // null until checked
    private bool? isLoggedIn;

    protected override async Task OnInitializedAsync() => isLoggedIn = await HasSessionAsync();

    // The access token is short-lived. Asking the store for a valid one renews it with the
    // refresh token, so someone who is still logged in is not asked to log in again.
    private async Task<bool> HasSessionAsync()
    {
        try
        {
            return await TokenStore.GetValidAccessTokenAsync() is not null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private string LoginUrl =>
        $"/login?invite={Uri.EscapeDataString(Code)}";

    private string RegisterUrl =>
        $"/register?invite={Uri.EscapeDataString(Code)}";

    private async Task JoinTripAsync()
    {
        if (loading)
            return;

        if (string.IsNullOrWhiteSpace(Code))
        {
            error = "Invalid invitation link.";
            return;
        }

        if (!await HasSessionAsync())
        {
            Nav.NavigateTo(LoginUrl);
            return;
        }

        loading = true;
        error = null;

        try
        {
            var request = new AcceptInviteLinkRequest
            {
                Token = Code
            };

            await InviteService.AcceptInviteLinkAsync(request);

            Nav.NavigateTo("/trips");
        }
        catch (HttpRequestException e)
            when (e.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            Nav.NavigateTo(LoginUrl);
        }
        catch (HttpRequestException e)
            when (e.StatusCode == System.Net.HttpStatusCode.NotFound ||
                  e.StatusCode == System.Net.HttpStatusCode.Conflict || // expired
                  e.StatusCode == System.Net.HttpStatusCode.Gone ||
                  e.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            error = "This invitation link is invalid or has expired.";
        }
        catch (Exception)
        {
            error = "Unable to join the trip. Please try again.";
        }
        finally
        {
            loading = false;
        }
    }
}
