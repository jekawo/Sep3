using Microsoft.AspNetCore.SignalR.Client;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;
public class NotificationState : IAsyncDisposable
{
    private readonly INotificationService notificationService;
    private readonly TokenStore tokenStore;
    private readonly Uri hubUrl;

    private HubConnection? connection;
    private bool wasLoggedIn;

    public NotificationState(
        INotificationService notificationService, TokenStore tokenStore, Uri apiBaseAddress)
    {
        this.notificationService = notificationService;
        this.tokenStore = tokenStore;
        hubUrl = new Uri(apiBaseAddress, "/hub");

        tokenStore.OnChange += HandleTokenChange;
        HandleTokenChange();
    }

    public long UnreadCount { get; private set; }

    public event Action? OnChange;

    public event Action<NotificationDto>? OnReceived;

    public async Task RefreshAsync()
    {
        try
        {
            UnreadCount = await notificationService.GetUnreadCountAsync();
            OnChange?.Invoke();
        }
        catch (Exception)
        {
        }
    }

    private void HandleTokenChange()
    {
        var loggedIn = tokenStore.IsLoggedIn;

        if (loggedIn && !wasLoggedIn)
        {
            _ = StartAsync();
        }
        else if (!loggedIn && wasLoggedIn)
        {
            UnreadCount = 0;
            _ = StopAsync();
            OnChange?.Invoke();
        }
        else if (loggedIn && connection?.State == HubConnectionState.Disconnected)
        {
            _ = StartAsync();
        }

        wasLoggedIn = loggedIn;
    }

    private async Task StartAsync()
    {
        await StopAsync();

        try
        {
            connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                    options.AccessTokenProvider = () => Task.FromResult(tokenStore.Tokens?.Token))
                .WithAutomaticReconnect()
                .Build();

            connection.On<NotificationDto>("ReceiveNotification", notification =>
            {
                UnreadCount++;
                OnReceived?.Invoke(notification);
                OnChange?.Invoke();
            });

            await connection.StartAsync();
            await RefreshAsync();
        }
        catch (Exception)
        {
        }
    }

    private async Task StopAsync()
    {
        if (connection is null)
        {
            return;
        }

        var old = connection;
        connection = null;

        try
        {
            await old.DisposeAsync();
        }
        catch (Exception)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        tokenStore.OnChange -= HandleTokenChange;
        await StopAsync();
    }
}