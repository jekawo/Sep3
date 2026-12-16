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

public partial class TravelCard : ComponentBase
{
    /// <summary>The booking or agreement to show.</summary>
    [Parameter, EditorRequired] public TravelBookingDto Travel { get; set; } = default!;

    /// <summary>The logged-in user's id – shows "You" first in the avatars and "Added by you".</summary>
    [Parameter, EditorRequired] public int CurrentUserId { get; set; }

    /// <summary>Show the pencil in the top right corner.</summary>
    [Parameter] public bool ShowEdit { get; set; } = true;

    /// <summary>Called when the pencil is clicked. The page decides what to open.</summary>
    [Parameter] public EventCallback OnEdit { get; set; }

    private const int MaxAvatars = 4;

    /// <summary>Called when the booking's attachments are requested.</summary>
    [Parameter]
    public EventCallback OnShowFiles { get; set; }

    private bool CanAccessFiles =>
        Travel.CreatedBy.Id == CurrentUserId
        || Travel.Travellers.Any(t => t.Id == CurrentUserId);

    /// You first, then everyone else in the order the API sent them.
    private List<UserSummaryDto> OrderedTravellers =>
        Travel.Travellers.OrderBy(t => t.Id == CurrentUserId ? 0 : 1).ToList();

    /// "Ref DSB-4471" for a booking with a reference, else "Added by Emre" / "Added by you".
    private string MetaText
    {
        get
        {
            if (Travel.Kind == TravelKind.Booking && !string.IsNullOrWhiteSpace(Travel.Reference))
                return $"Ref {Travel.Reference}";

            var name = Travel.CreatedBy.Id == CurrentUserId ? "you" : Travel.CreatedBy.Name;
            return $"Added by {name}";
        }
    }
}
