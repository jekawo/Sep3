using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services;

namespace Tagalong.Client.Components.Layout;

/// <summary>The frame around every page. Starts live updates once the user is logged in.</summary>
public partial class MainLayout : LayoutComponentBase, IDisposable
{
    public MainLayout(NavigationManager nav, NotificationState notifications, LiveUpdateService updateService, TokenStore tokens)
    {
        navigationManager = nav;
        notificationService = notifications;
        liveUpdateService = updateService;
        tokenStore = tokens;
    }

    public NavigationManager navigationManager { get; }
    public NotificationState notificationService { get; }
    public LiveUpdateService liveUpdateService { get; }
    public TokenStore tokenStore { get; }

    // Connects after the first render, so prerendering on the server does not open a connection.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            await tokenStore.InitializeAsync();

            if (tokenStore.Tokens is not null)
            {
                liveUpdateService.RemovedFromTrip += OnRemovedFromTrip;
                await liveUpdateService.StartAsync();
                await notificationService.StartAsync();
            }
        }
        catch (Exception)
        {
            // Live updates are optional: without them the pages still work, they just refresh later.
        }
    }

    // Looking at a trip the user was just removed from: go to the list of trips.
    private void OnRemovedFromTrip(long tripId)
    {
        if (navigationManager.ToBaseRelativePath(navigationManager.Uri).StartsWith($"trips/{tripId}/", StringComparison.OrdinalIgnoreCase))
        {
            _ = InvokeAsync(() => navigationManager.NavigateTo("trips"));
        }
    }

    public void Dispose() => liveUpdateService.RemovedFromTrip -= OnRemovedFromTrip;

    // The layout gets a new Body on every navigation, so this is re-checked each time.
    private bool OnNotificationsPage =>
        NavSections.Get(navigationManager.ToBaseRelativePath(navigationManager.Uri)) == NavSection.Notifications;

    private bool OnAccountPage =>
        NavSections.Get(navigationManager.ToBaseRelativePath(navigationManager.Uri)) == NavSection.Account;
}
