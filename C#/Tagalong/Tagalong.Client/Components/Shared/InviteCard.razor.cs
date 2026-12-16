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
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Shared;

public partial class InviteCard : ComponentBase
{
    [Parameter, EditorRequired]
    public PendingInviteResponse Invite { get; set; } = default!;

    [Parameter]
    public EventCallback OnDecline { get; set; }

    private string Meta => TripFormatting.Meta(Invite.Trip);
}
