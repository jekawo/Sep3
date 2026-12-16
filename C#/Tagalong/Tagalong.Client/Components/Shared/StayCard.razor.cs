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
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class StayCard : ComponentBase
{
    [Parameter, EditorRequired] public StayBookingDto Stay { get; set; } = default!;
    [Parameter, EditorRequired]
    public int CurrentUserId { get; set; }
    private const int MaxAvatars = 4;
    private List<UserSummaryDto> OrderedGuests =>
        Stay.Guests.OrderBy(guest => guest.Id == CurrentUserId ? 0 : 1).ToList();
    [Parameter] public bool ShowEdit { get; set; } = true;
    [Parameter] public EventCallback OnEdit { get; set; }
    
    /// <summary>Called when the stay's attachments are requested.</summary>
    [Parameter]
    public EventCallback OnShowFiles { get; set; }

    private bool CanAccessFiles =>
        Stay.CreatedBy.Id == CurrentUserId
        || Stay.Guests.Any(g => g.Id == CurrentUserId);
}
