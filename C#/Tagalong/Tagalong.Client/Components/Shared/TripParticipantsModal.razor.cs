using Microsoft.AspNetCore.Components;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

/// <summary>Lists who is on a trip.</summary>
public partial class TripParticipantsModal : ComponentBase
{
    [Parameter] public List<UserSummaryDto> Participants { get; set; } = new();
    [Parameter] public bool Show { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }
    [Parameter] public int CurrentUserId { get; set; }
}
