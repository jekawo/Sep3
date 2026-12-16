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
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Pages;

public partial class AcceptInvite : ComponentBase
{
    public AcceptInvite(IInviteService inviteService, CurrentUser me, NavigationManager nav)
    {
        InviteService = inviteService;
        Me = me;
        Nav = nav;
    }

    private readonly IInviteService InviteService;
    private readonly CurrentUser Me;
    private readonly NavigationManager Nav;

    [Parameter] public long InviteId { get; set; }

    private PendingInviteResponse? invite;

    private bool loading = true;
    private bool accepting;
    private bool declining;

    private bool processing => accepting || declining;

    private string? error;

    protected override async Task OnParametersSetAsync()
    {
        await LoadInviteAsync();
    }

    private async Task LoadInviteAsync()
    {
        loading = true;
        error = null;
        invite = null;

        try
        {
            var invites =
                await InviteService.GetPendingInvitesAsync();

            invite = invites.FirstOrDefault(
                i => i.Id == InviteId);

            if (invite is null)
            {
                error = "This invitation is no longer available.";
            }
        }
        catch (Exception)
        {
            error = "Unable to load invitation. Please try again.";
        }
        finally
        {
            loading = false;
        }
    }

    private async Task AcceptInviteAsync()
    {
        if (processing || invite is null)
            return;

        accepting = true;
        error = null;

        try
        {
            await InviteService.AcceptDirectInviteAsync(InviteId);

            Nav.NavigateTo("/trips");
        }
        catch (Exception)
        {
            error = "Unable to accept invitation. Please try again.";
        }
        finally
        {
            accepting = false;
        }
    }

    private async Task DeclineInviteAsync()
    {
        if (processing || invite is null)
            return;

        declining = true;
        error = null;

        try
        {
            await InviteService.DeclineAsync(InviteId);

            Nav.NavigateTo("/trips");
        }
        catch (Exception)
        {
            error = "Unable to decline invitation. Please try again.";
        }
        finally
        {
            declining = false;
        }
    }
}
