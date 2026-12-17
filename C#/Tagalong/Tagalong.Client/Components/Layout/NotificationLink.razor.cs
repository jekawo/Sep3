using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services;

namespace Tagalong.Client.Components.Layout;

/// <summary>Link to the notifications page with a badge for unread ones.</summary>
public partial class NotificationLink : ComponentBase, IDisposable
{
    public NotificationLink(NotificationState State)
    {
        this.notificationState = State;
    }

    [Parameter] public bool Compact { get; set; }

    [Parameter] public bool Active { get; set; }

    private string CountText => notificationState.UnreadCount > 99 ? "99+" : notificationState.UnreadCount.ToString();

    private string Label => notificationState.UnreadCount > 0
        ? $"Notifications, {notificationState.UnreadCount} unread"
        : "Notifications";

    private readonly NotificationState notificationState;

    protected override void OnInitialized() => notificationState.OnChange += HandleChange;

    private void HandleChange() => _ = InvokeAsync(StateHasChanged);

    public void Dispose() => notificationState.OnChange -= HandleChange;
}
