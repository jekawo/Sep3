using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Tagalong.Contracts;
using TypedSignalR.Client;

namespace Tagalong.Client.Services;

/// <summary>
/// Keeps one SignalR connection while the user is logged in and listens to the trip that is
/// selected (or the only trip). When someone else changes the trip, the cache is cleared for what
/// changed and <see cref="Updated"/> tells open pages to fetch again.
/// </summary>
public sealed class LiveUpdateService : IAsyncDisposable
{
    private const string DefaultHubUrl = "https://localhost:7092/hub";

    private readonly ApiCache cache;
    private readonly TokenStore tokenStore;
    private readonly SelectedTripState state;
    private readonly IConfiguration configuration;
    private readonly SemaphoreSlim gate = new(1, 1);

    private HubConnection? connection;
    private ILiveHub? hub;
    private long? joinedTripId;

    public LiveUpdateService(
        ApiCache cache, TokenStore tokenStore, SelectedTripState state, IConfiguration configuration)
    {
        this.cache = cache;
        this.tokenStore = tokenStore;
        this.state = state;
        this.configuration = configuration;
    }

    /// <summary>Raised after the cache was cleared. The scope is null when everything was cleared.</summary>
    public event Action<long, LiveScope?>? Updated;

    /// <summary>Raised after something changed for the user, such as a new invite.</summary>
    public event Action<UserScope>? UserUpdated;

    /// <summary>Raised when the user was removed from a trip, after its data was dropped.</summary>
    public event Action<long>? RemovedFromTrip;

    public bool IsConnected => connection?.State == HubConnectionState.Connected;

    /// <summary>Connects if not connected yet. Call it once the user is logged in.</summary>
    public async Task StartAsync()
    {
        await gate.WaitAsync();

        try
        {
            if (connection is not null)
            {
                return;
            }

            var hubUrl = configuration["WebApi:HubUrl"] ?? DefaultHubUrl;

            var newConnection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                    // Asked for again on every reconnect, so a refreshed token is used.
                    options.AccessTokenProvider = () => tokenStore.GetValidAccessTokenAsync())
                .WithAutomaticReconnect()
                .Build();

            hub = newConnection.CreateHubProxy<ILiveHub>();
            newConnection.Register<IHubCallbacks>(new LiveCallbacks(OnDataChanged, OnUserChanged, OnRemoved, OnSessionEnded));
            newConnection.Reconnected += _ => OnReconnectedAsync();

            await newConnection.StartAsync();

            connection = newConnection;
            tokenStore.LiveConnectionId = newConnection.ConnectionId;
            state.OnChange += OnSelectionChanged;
            tokenStore.SignedOut += OnSignedOut;

            await SyncGroupAsync();
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Tells everyone else listening to the trip that the scope changed.</summary>
    public async Task TriggerUpdateAsync(long tripId, LiveScope scope)
    {
        if (hub is null || !IsConnected)
        {
            return;
        }

        await hub.TriggerUpdate(tripId, scope);
    }

    /// <summary>Closes the connection and clears the cache.</summary>
    public async Task StopAsync()
    {
        await gate.WaitAsync();

        try
        {
            state.OnChange -= OnSelectionChanged;
            tokenStore.SignedOut -= OnSignedOut;

            var old = connection;
            connection = null;
            hub = null;
            joinedTripId = null;
            tokenStore.LiveConnectionId = null;

            if (old is not null)
            {
                await old.DisposeAsync();
            }

            // Another user may log in next, and must not see this one's data.
            cache.Clear();
        }
        finally
        {
            gate.Release();
        }
    }

    // The group is left and joined as the selection changes.
    private void OnSelectionChanged() => _ = SyncGroupSafeAsync();

    private void OnSignedOut() => _ = StopAsync();

    private async Task SyncGroupSafeAsync()
    {
        await gate.WaitAsync();

        try
        {
            await SyncGroupAsync();
        }
        catch (Exception)
        {
            // Not being in the group only means missing live updates; the next change tries again.
        }
        finally
        {
            gate.Release();
        }
    }

    // Callers hold the gate.
    private async Task SyncGroupAsync()
    {
        if (hub is null || !IsConnected)
        {
            return;
        }

        long? wanted = state.LiveTripId;

        if (wanted == joinedTripId)
        {
            return;
        }

        if (joinedTripId is long old)
        {
            joinedTripId = null;
            await hub.LeaveTrip(old);
        }

        if (wanted is long next)
        {
            await hub.JoinTrip(next);
            joinedTripId = next;
        }
    }

    // Groups are forgotten when the connection drops, and updates were missed meanwhile.
    private async Task OnReconnectedAsync()
    {
        joinedTripId = null;
        // The id changes with a new connection.
        tokenStore.LiveConnectionId = connection?.ConnectionId;
        cache.Clear();
        Updated?.Invoke(0, null);

        await SyncGroupSafeAsync();
    }

    private Task OnDataChanged(long tripId, LiveScope scope)
    {
        cache.Invalidate(tripId, scope);
        Updated?.Invoke(tripId, Enum.IsDefined(scope) ? scope : null);

        return Task.CompletedTask;
    }

    private Task OnUserChanged(UserScope scope)
    {
        if (scope == UserScope.Trips)
        {
            cache.InvalidateTrips();
        }

        UserUpdated?.Invoke(scope);

        return Task.CompletedTask;
    }

    // The user logged out, here or on another device, which ended every session. The refresh token
    // is gone, so this device is signed out too; that also stops this service. It happens apart
    // from this call, because stopping disposes the connection that is calling.
    private Task OnSessionEnded()
    {
        _ = Task.Run(tokenStore.ClearTokensAsync);

        return Task.CompletedTask;
    }

    // The server already took this connection out of the group.
    private Task OnRemoved(long tripId)
    {
        if (joinedTripId == tripId)
        {
            joinedTripId = null;
        }

        cache.InvalidateAll(tripId);
        state.Forget(tripId);
        RemovedFromTrip?.Invoke(tripId);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() => await StopAsync();

    /// <summary>Passes the server's messages on to the service.</summary>
    private sealed class LiveCallbacks(
        Func<long, LiveScope, Task> onDataChanged,
        Func<UserScope, Task> onUserChanged,
        Func<long, Task> onRemoved,
        Func<Task> onSessionEnded) : IHubCallbacks
    {
        /// <inheritdoc />
        public Task ReceiveGreeting(string name, string message) => Task.CompletedTask;

        /// <inheritdoc />
        public Task DataChanged(long tripId, LiveScope scope) => onDataChanged(tripId, scope);

        /// <inheritdoc />
        public Task UserDataChanged(UserScope scope) => onUserChanged(scope);

        /// <inheritdoc />
        public Task RemovedFromTrip(long tripId) => onRemoved(tripId);

        /// <inheritdoc />
        public Task SessionEnded() => onSessionEnded();
    }
}
