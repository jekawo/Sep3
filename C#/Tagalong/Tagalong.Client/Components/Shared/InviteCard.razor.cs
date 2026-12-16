using Microsoft.AspNetCore.Components;
using Tagalong.Client.Helpers;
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
