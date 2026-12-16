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

namespace Tagalong.Client.Components.Shared;

public partial class TripCard : ComponentBase
{
    
    [Parameter, EditorRequired] public TripDto Trip { get; set; } = default!;

    [Parameter] public bool IsSelected { get; set; }

    [Parameter] public bool ShowSelect { get; set; }

    [Parameter] public bool ShowEdit { get; set; }

    [Parameter] public bool ShowInvite { get; set; }

    [Parameter] public EventCallback OnSelect { get; set; }

    [Parameter] public EventCallback OnUnselect { get; set; }
    
    [Parameter] public bool IsNextUp { get; set; }
    [Parameter] public bool ShowParticipantsModal { get; set; }
    [Parameter] public int CurrentUserId { get; set; }

    // ----- Helpers -----
    private const int MaxAvatars = 5;

    private List<UserSummaryDto> Participants => Trip.Participants ?? new();
    
    private string Meta => TripFormatting.Meta(Trip);
    
    private bool showParticipants;

    private void OpenParticipants()
    {
        showParticipants = true;
    }

    private void CloseParticipants()
    {
        showParticipants = false;
    }
}
