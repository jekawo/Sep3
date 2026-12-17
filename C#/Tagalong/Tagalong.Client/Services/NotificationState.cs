using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;

namespace Tagalong.Client.Services;

/// <summary>
/// The number of unread notifications, for the badge in the navigation. It uses the live connection
/// that <see cref="LiveUpdateService"/> already keeps: the server tells this client when its
/// notifications changed, and the count is fetched again. Call <see cref="StartAsync"/> once the user is
/// logged in.
/// </summary>
public sealed class NotificationState(
    INotificationService notifications, LiveUpdateService live, TokenStore tokenStore) : IDisposable
{
    private bool started;

    public long UnreadCount { get; private set; }

    /// <summary>Raised when the count changed, and when the notifications changed (the list should be fetched again).</summary>
    public event Action? OnChange;

    /// <summary>Starts following the unread count.</summary>
    public async Task StartAsync()
    {
        if (started)
        {
            return;
        }

        started = true;
        live.UserUpdated += OnUserUpdated;
        live.Updated += OnUpdated;
        tokenStore.SignedOut += OnSignedOut;

        await RefreshAsync();
    }

    /// <summary>Fetches the count again. A failure keeps the old count: the badge is not important enough to show an error.</summary>
    public async Task RefreshAsync()
    {
        try
        {
            UnreadCount = await notifications.GetUnreadCountAsync();
        }
        catch (Exception)
        {
            return;
        }

        OnChange?.Invoke();
    }

    private void OnUserUpdated(UserScope scope)
    {
        if (scope == UserScope.Notifications)
        {
            _ = RefreshAsync();
        }
    }

    // Tripid 0 means the connection came back after a break, so notifications may have been missed.
    private void OnUpdated(long tripId, LiveScope? scope)
    {
        if (tripId == 0)
        {
            _ = RefreshAsync();
        }
    }

    private void OnSignedOut()
    {
        Stop();
        UnreadCount = 0;
        OnChange?.Invoke();
    }

    private void Stop()
    {
        live.UserUpdated -= OnUserUpdated;
        live.Updated -= OnUpdated;
        tokenStore.SignedOut -= OnSignedOut;
        started = false;
    }

    /// <inheritdoc />
    public void Dispose() => Stop();
}
