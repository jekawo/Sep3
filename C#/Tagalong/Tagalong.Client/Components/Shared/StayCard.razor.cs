using Microsoft.AspNetCore.Components;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

/// <summary>One accommodation booking.</summary>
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
